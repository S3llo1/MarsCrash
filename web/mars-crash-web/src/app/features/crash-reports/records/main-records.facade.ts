import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '@core/auth/auth.service';
import { MainRecordRow, ProvinceDto, DistrictDto, AuthorityOfficeDto, JurisdictionMatch, ReportCounts, ReportPage } from '@core/models/mars-crash.models';
import { ReportEventsService } from '@core/realtime/report-events.service';
import { LookupService } from '@core/api/lookup.service';

export type StatusFilter = 'ALL' | 'New' | 'Incomplete' | 'Returned' | 'Submitted' | 'Verified' | 'Expired' | 'Cancelled';
export type ExpiryTone = 'ok' | 'warn' | 'critical';

const STATUS_TABS: { key: StatusFilter; label: string }[] = [
  { key: 'ALL', label: 'All' },
  { key: 'New', label: 'New' },
  { key: 'Incomplete', label: 'Incomplete' },
  { key: 'Returned', label: 'Returned' },
  { key: 'Submitted', label: 'Awaiting review' },
  { key: 'Verified', label: 'Verified' },
  { key: 'Expired', label: 'Expired' },
  { key: 'Cancelled', label: 'Cancelled' },
];

const HOUR_MS = 1000 * 60 * 60;

export type SortKey = 'created' | 'updated' | 'marsId' | 'status';

/** How often the list refreshes itself in the background. */
const AUTO_REFRESH_MS = 30_000;

/** Rows per page offered in the table footer. */
export const PAGE_SIZES = [15, 25, 50] as const;
const EMPTY_COUNTS: ReportCounts = {
  all: 0, new: 0, incomplete: 0, submitted: 0, expired: 0, cancelled: 0, expiringWithin24h: 0, returned: 0, verified: 0,
};

@Injectable()
export class MainRecordsFacade {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  readonly auth = inject(AuthService);
  private readonly lookupService = inject(LookupService);
  readonly realtime = inject(ReportEventsService);

  // Server-side paging: the table holds one page; counts cover everything the user may see.
  readonly rows = signal<MainRecordRow[]>([]);
  readonly counts = signal<ReportCounts>(EMPTY_COUNTS);
  readonly page = signal(1);
  readonly pageSize = signal<number>(25);
  readonly total = signal(0);
  readonly pageSizes = PAGE_SIZES;
  readonly sortKey = signal<SortKey>('created');
  readonly sortDesc = signal(true);
  /** Only the reports this user captured. */
  readonly mineOnly = signal(false);
  readonly exporting = signal(false);

  readonly statusFilter = signal<StatusFilter>('ALL');
  readonly searchQuery = signal<string>('');
  readonly loading = signal(true);

  readonly showCreate = signal(false);
  readonly provinces = signal<ProvinceDto[]>([]);
  readonly districts = signal<DistrictDto[]>([]);
  readonly offices = signal<AuthorityOfficeDto[]>([]);
  readonly nearestOffices = signal<AuthorityOfficeDto[]>([]);
  /** Station suggested from GPS (CR1 Rule 6); the officer may pick another. */
  readonly match = signal<JurisdictionMatch | null>(null);
  readonly locating = signal(false);
  readonly gpsError = signal<string | null>(null);

  readonly selectedProvinceId = signal<number>(3);
  readonly selectedDistrictId = signal<string>('');
  readonly selectedStationId = signal<string>('');
  readonly paperBarcode = signal<string>('');
  readonly creating = signal(false);

  readonly userMenuOpen = signal(false);
  readonly downloadingId = signal<string | null>(null);
  readonly copiedId = signal<string | null>(null);

  /** Ticks every minute so expiry countdowns and relative times stay live under OnPush. */
  readonly now = signal(Date.now());
  readonly skeletonRows = [1, 2, 3, 4, 5];

  // Live KPI Strip Metrics
  readonly totalCount = computed(() => this.counts().all);
  readonly draftCount = computed(() => this.counts().new + this.counts().incomplete + this.counts().returned);
  readonly submittedCount = computed(() => this.counts().submitted + this.counts().verified);
  readonly closedCount = computed(() => this.counts().expired + this.counts().cancelled);
  readonly urgentCount = computed(() => this.counts().expiringWithin24h);

  readonly pageCount = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize())));
  readonly firstRow = computed(() => (this.total() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1));
  readonly lastRow = computed(() => Math.min(this.page() * this.pageSize(), this.total()));
  /** Page buttons: first, last, and two either side of the current page; null marks a gap. */
  readonly pageNumbers = computed<(number | null)[]>(() => {
    const n = this.pageCount(), p = this.page();
    const keep = [...new Set([1, n, p - 2, p - 1, p, p + 1, p + 2].filter(x => x >= 1 && x <= n))].sort((a, b) => a - b);
    return keep.flatMap((x, i) => (i > 0 && x - keep[i - 1] > 1 ? [null, x] : [x]));
  });

  readonly composition = computed(() => {
    const total = this.totalCount();
    const pct = (n: number) => (total ? Math.round((n / total) * 100) : 0);
    return {
      draft: pct(this.draftCount()),
      submitted: pct(this.submittedCount()),
      closed: pct(this.closedCount()),
    };
  });

  readonly tabs = computed(() => {
    const c = this.counts();
    const byKey: Record<StatusFilter, number> = {
      ALL: c.all, New: c.new, Incomplete: c.incomplete, Returned: c.returned, Submitted: c.submitted,
      Verified: c.verified, Expired: c.expired, Cancelled: c.cancelled,
    };
    return STATUS_TABS.map(t => ({ ...t, count: byKey[t.key] }));
  });

  readonly selectedProvince = computed(
    () => this.provinces().find(p => p.id === Number(this.selectedProvinceId())) ?? null
  );

  readonly greeting = computed(() => {
    const h = new Date(this.now()).getHours();
    return h < 12 ? 'Good morning' : h < 17 ? 'Good afternoon' : 'Good evening';
  });

  readonly hasActiveFilters = computed(() =>
    this.statusFilter() !== 'ALL' || !!this.searchQuery().trim() || this.mineOnly() || this.sortKey() !== 'created' || !this.sortDesc());

  /** The current page (status filter and search run on the server). */
  readonly filteredRows = computed(() => this.rows());

  private searchTimer: ReturnType<typeof setTimeout> | null = null;
  private liveTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    const timer = setInterval(() => this.now.set(Date.now()), 60_000);
    this.destroyRef.onDestroy(() => {
      clearInterval(timer);
      if (this.searchTimer) clearTimeout(this.searchTimer);
      if (this.liveTimer) clearTimeout(this.liveTimer);
    });

    // The list keeps itself current: a quiet refresh every 30 s while the tab is visible, straight away when the
    // officer comes back to the tab, and on live report events. The table stays on screen (no spinner).
    const poll = setInterval(() => { if (document.visibilityState === 'visible') this.scheduleLiveRefresh(); }, AUTO_REFRESH_MS);
    const onVisible = () => { if (document.visibilityState === 'visible') this.scheduleLiveRefresh(); };
    document.addEventListener('visibilitychange', onVisible);
    this.destroyRef.onDestroy(() => {
      clearInterval(poll);
      document.removeEventListener('visibilitychange', onVisible);
    });
    this.realtime.changes$.pipe(takeUntilDestroyed()).subscribe(() => this.scheduleLiveRefresh());
    this.realtime.resynced$.pipe(takeUntilDestroyed()).subscribe(() => this.scheduleLiveRefresh());
    void this.init();
  }

  async init(): Promise<void> {
    await this.loadReports();
    const lookups = await this.lookupService.ensureLoaded();
    this.provinces.set(lookups.provinces);
    await this.onProvinceChange(this.selectedProvinceId());
  }

  /** Loads the current page. quiet = keep the table on screen (live refresh) instead of showing the spinner. */
  async loadReports(quiet = false): Promise<void> {
    if (!quiet) this.loading.set(true);
    try {
      const params = this.filterParams().set('page', this.page()).set('pageSize', this.pageSize());
      const data = await firstValueFrom(this.http.get<ReportPage>('/api/crash-reports', { params }));
      this.rows.set(data.items);
      this.counts.set(data.counts);
      this.total.set(data.total);
      this.page.set(data.page); // the server clamps a page past the end
    } finally {
      this.loading.set(false);
    }
  }

  /** Status, search, "mine" and sort: shared by the list and the CSV export. */
  private filterParams(): HttpParams {
    let params = new HttpParams().set('sort', this.sortKey()).set('desc', this.sortDesc());
    if (this.statusFilter() !== 'ALL') params = params.set('status', this.statusFilter());
    if (this.searchQuery().trim()) params = params.set('search', this.searchQuery().trim());
    if (this.mineOnly()) params = params.set('mine', true);
    return params;
  }

  /** Click a column: sort by it (newest / Z first); click again to flip. */
  sortBy(key: SortKey): void {
    if (this.sortKey() === key) this.sortDesc.update(d => !d);
    else {
      this.sortKey.set(key);
      this.sortDesc.set(key !== 'marsId' && key !== 'status');
    }
    this.page.set(1);
    void this.loadReports();
  }

  ariaSort(key: SortKey): 'ascending' | 'descending' | null {
    return this.sortKey() === key ? (this.sortDesc() ? 'descending' : 'ascending') : null;
  }

  toggleMine(): void {
    this.mineOnly.update(m => !m);
    this.page.set(1);
    void this.loadReports();
  }

  /** Admins: the filtered list as a CSV file (no personal data, at most 5000 rows). */
  async exportCsv(): Promise<void> {
    if (this.exporting()) return;
    this.exporting.set(true);
    try {
      const blob = await firstValueFrom(
        this.http.get('/api/crash-reports/export', { params: this.filterParams(), responseType: 'blob' }));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `mars-reports-${new Date().toISOString().slice(0, 10)}.csv`;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 10_000);
    } finally {
      this.exporting.set(false);
    }
  }

  setStatus(status: StatusFilter): void {
    if (status === this.statusFilter()) return;
    this.statusFilter.set(status);
    this.page.set(1);
    void this.loadReports();
  }

  /** Debounced: the server is asked once typing pauses. */
  setSearch(query: string): void {
    this.searchQuery.set(query);
    if (this.searchTimer) clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => {
      this.page.set(1);
      void this.loadReports();
    }, query ? 300 : 0);
  }

  goToPage(page: number): void {
    const next = Math.min(Math.max(1, page), this.pageCount());
    if (next === this.page()) return;
    this.page.set(next);
    void this.loadReports();
  }

  /** Keeps the first visible row on screen when the page size changes. */
  setPageSize(size: number): void {
    if (size === this.pageSize()) return;
    const firstIndex = (this.page() - 1) * this.pageSize();
    this.pageSize.set(size);
    this.page.set(Math.floor(firstIndex / size) + 1);
    void this.loadReports();
  }

  /** Several triggers often arrive together: refresh once. Skipped while a page is already loading. */
  private scheduleLiveRefresh(): void {
    if (this.loading()) return;
    if (this.liveTimer) clearTimeout(this.liveTimer);
    this.liveTimer = setTimeout(() => void this.loadReports(true), 400);
  }

  toggleUserMenu(): void {
    this.userMenuOpen.update(v => !v);
  }

  closeUserMenu(): void {
    this.userMenuOpen.set(false);
  }

  logout(): void {
    this.userMenuOpen.set(false);
    void this.auth.logout();
  }

  openCreate(): void {
    this.userMenuOpen.set(false);
    this.showCreate.set(true);
  }

  closeCreate(): void {
    if (this.creating()) return;
    this.showCreate.set(false);
    this.paperBarcode.set('');
    this.nearestOffices.set([]);
    this.match.set(null);
    this.gpsError.set(null);
  }

  onEscape(): void {
    if (this.showCreate()) this.closeCreate();
    else this.closeUserMenu();
  }

  resetFilters(): void {
    this.statusFilter.set('ALL');
    this.searchQuery.set('');
    this.mineOnly.set(false);
    this.sortKey.set('created');
    this.sortDesc.set(true);
    this.page.set(1);
    void this.loadReports();
  }

  async onProvinceChange(provinceId: number): Promise<void> {
    this.selectedProvinceId.set(provinceId);
    const dists = await this.lookupService.getDistricts(provinceId);
    this.districts.set(dists);
    if (dists.length > 0) await this.onDistrictChange(dists[0].id);
    else {
      this.selectedDistrictId.set('');
      this.offices.set([]);
    }
  }

  async onDistrictChange(districtId: string): Promise<void> {
    this.selectedDistrictId.set(districtId);
    const offs = await this.lookupService.getOffices(districtId);
    this.offices.set(offs);
    this.selectedStationId.set(offs[0]?.id ?? '');
  }

  detectNearestStations(): void {
    if (!navigator.geolocation) {
      this.gpsError.set('Location is not available on this device.');
      return;
    }
    this.locating.set(true);
    this.gpsError.set(null);
    navigator.geolocation.getCurrentPosition(
      async pos => {
        try {
          const match = await this.lookupService.matchLocation(pos.coords.latitude, pos.coords.longitude);
          this.match.set(match);
          this.nearestOffices.set(match.nearby);
          if (match.station && (match.method === 'Precinct' || match.method === 'Nearest')) await this.pickNearest(match.station);
          else if (match.method === 'OutsideSouthAfrica') this.gpsError.set('Your location is outside South Africa. Select the station manually.');
          else if (match.method === 'TooFar') this.gpsError.set('The nearest station on record is far from you. Confirm or select the station manually.');
          else this.gpsError.set('No stations found near your location. Select the station manually.');
        } catch {
          this.gpsError.set('Could not load nearby stations. Try again.');
        } finally {
          this.locating.set(false);
        }
      },
      () => {
        this.locating.set(false);
        this.gpsError.set('Location permission denied. Select the station manually.');
      },
      { enableHighAccuracy: true, timeout: 10_000 }
    );
  }

  /** Reloads the cascading lists so the selects actually show the picked station. */
  async pickNearest(o: AuthorityOfficeDto): Promise<void> {
    if (o.provinceId && o.provinceId !== this.selectedProvinceId()) {
      this.selectedProvinceId.set(o.provinceId);
      this.districts.set(await this.lookupService.getDistricts(o.provinceId));
    }
    if (o.districtId && o.districtId !== this.selectedDistrictId()) {
      this.selectedDistrictId.set(o.districtId);
      this.offices.set(await this.lookupService.getOffices(o.districtId));
    }
    this.selectedStationId.set(o.id);
  }

  async createReport(): Promise<void> {
    if (this.creating()) return;
    this.creating.set(true);
    try {
      const res = await firstValueFrom(
        this.http.post<{ id: string }>('/api/crash-reports', {
          provinceId: Number(this.selectedProvinceId()),
          districtId: this.selectedDistrictId() || null,
          occurredAtStationId: this.selectedStationId() || null,
          reportedAtOfficeId: this.selectedStationId() || null,
          paperBookBarcode: this.paperBarcode() || null,
          suggestedStationId: this.match()?.station?.id ?? null,
        })
      );
      await this.router.navigate(['/reports', res.id]);
    } finally {
      this.creating.set(false);
    }
  }

  openReport(id: string): void {
    void this.router.navigate(['/reports', id]);
  }

  // Authenticated PDF Download (sends JWT via authInterceptor)
  async downloadPdf(row: MainRecordRow): Promise<void> {
    if (this.downloadingId()) return;
    this.downloadingId.set(row.id);
    try {
      const blob = await firstValueFrom(
        this.http.get(`/api/crash-reports/${row.id}/pdf`, { responseType: 'blob' })
      );
      const url = URL.createObjectURL(blob);
      window.open(url, '_blank');
      setTimeout(() => URL.revokeObjectURL(url), 10000);
    } finally {
      this.downloadingId.set(null);
    }
  }

  async copyRef(row: MainRecordRow): Promise<void> {
    try {
      await navigator.clipboard.writeText(row.marsId);
      this.copiedId.set(row.id);
      setTimeout(() => {
        if (this.copiedId() === row.id) this.copiedId.set(null);
      }, 1500);
    } catch {
      /* clipboard blocked — silently ignore */
    }
  }

  isDraft(row: MainRecordRow): boolean {
    // Returned = sent back by the reviewer: open for editing again, with a rework deadline.
    return row.status === 'New' || row.status === 'Incomplete' || row.status === 'Returned';
  }

  private hoursLeft(row: MainRecordRow): number | null {
    if (!row.expiresAtUtc || !this.isDraft(row)) return null;
    return (new Date(row.expiresAtUtc).getTime() - this.now()) / HOUR_MS;
  }

  getExpiryLabel(row: MainRecordRow): string | null {
    const h = this.hoursLeft(row);
    if (h === null) return null;
    if (h <= 0) return 'Window closed';
    if (h < 1) return `${Math.max(1, Math.floor(h * 60))}m left`;
    const hrs = Math.floor(h);
    return hrs >= 24 ? `${Math.floor(hrs / 24)}d ${hrs % 24}h left` : `${hrs}h left`;
  }

  getExpiryTone(row: MainRecordRow): ExpiryTone {
    const h = this.hoursLeft(row) ?? Infinity;
    return h < 6 ? 'critical' : h < 24 ? 'warn' : 'ok';
  }

  getRelativeTime(iso: string | null | undefined): string {
    if (!iso) return '';
    const mins = Math.floor((this.now() - new Date(iso).getTime()) / 60_000);
    if (mins < 1) return 'Just now';
    if (mins < 60) return `${mins}m ago`;
    const hrs = Math.floor(mins / 60);
    if (hrs < 24) return `${hrs}h ago`;
    return `${Math.floor(hrs / 24)}d ago`;
  }

  /** Masks SA ID numbers (DOB digits) — shows last 4 only. */
  maskId(id: string | null | undefined): string {
    if (!id) return '—';
    return id.length <= 4 ? id : `••••••${id.slice(-4)}`;
  }

  getProgressPct(row: MainRecordRow): number {
    return row.totalSections ? Math.round((row.savedSections / row.totalSections) * 100) : 0;
  }
}