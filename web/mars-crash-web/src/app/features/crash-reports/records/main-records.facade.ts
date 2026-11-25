import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { MainRecordRow, ProvinceDto, DistrictDto, AuthorityOfficeDto } from '../../core/models/mars-crash.models';
import { LookupService } from '../../core/services/lookup.service';

export type StatusFilter = 'ALL' | 'New' | 'Incomplete' | 'Submitted' | 'Expired' | 'Cancelled';
export type ExpiryTone = 'ok' | 'warn' | 'critical';

const STATUS_TABS: { key: StatusFilter; label: string }[] = [
  { key: 'ALL', label: 'All' },
  { key: 'New', label: 'New' },
  { key: 'Incomplete', label: 'Incomplete' },
  { key: 'Submitted', label: 'Submitted' },
  { key: 'Expired', label: 'Expired' },
  { key: 'Cancelled', label: 'Cancelled' },
];

const HOUR_MS = 1000 * 60 * 60;

@Injectable()
export class MainRecordsFacade {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  readonly auth = inject(AuthService);
  private readonly lookupService = inject(LookupService);

  readonly rows = signal<MainRecordRow[]>([]);
  readonly statusFilter = signal<StatusFilter>('ALL');
  readonly searchQuery = signal<string>('');
  readonly loading = signal(true);

  readonly showCreate = signal(false);
  readonly provinces = signal<ProvinceDto[]>([]);
  readonly districts = signal<DistrictDto[]>([]);
  readonly offices = signal<AuthorityOfficeDto[]>([]);
  readonly nearestOffices = signal<AuthorityOfficeDto[]>([]);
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
  readonly totalCount = computed(() => this.rows().length);
  readonly draftCount = computed(() => this.rows().filter(r => this.isDraft(r)).length);
  readonly submittedCount = computed(() => this.rows().filter(r => r.status === 'Submitted').length);
  readonly closedCount = computed(() => this.rows().filter(r => r.status === 'Expired' || r.status === 'Cancelled').length);
  readonly urgentCount = computed(() =>
    this.rows().filter(r => {
      const h = this.hoursLeft(r);
      return h !== null && h < 24;
    }).length
  );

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
    const rows = this.rows();
    return STATUS_TABS.map(t => ({
      ...t,
      count: t.key === 'ALL' ? rows.length : rows.filter(r => r.status === t.key).length,
    }));
  });

  readonly selectedProvince = computed(
    () => this.provinces().find(p => p.id === Number(this.selectedProvinceId())) ?? null
  );

  readonly greeting = computed(() => {
    const h = new Date(this.now()).getHours();
    return h < 12 ? 'Good morning' : h < 17 ? 'Good afternoon' : 'Good evening';
  });

  readonly hasActiveFilters = computed(() => this.statusFilter() !== 'ALL' || !!this.searchQuery().trim());

  readonly filteredRows = computed(() => {
    const f = this.statusFilter();
    const q = this.searchQuery().trim().toLowerCase();
    return this.rows().filter(r => {
      const matchesStatus = f === 'ALL' || r.status === f;
      const matchesQuery = !q ||
        r.marsId.toLowerCase().includes(q) ||
        r.reporterIdNumber.toLowerCase().includes(q) ||
        (r.paperBookBarcode ?? '').toLowerCase().includes(q);
      return matchesStatus && matchesQuery;
    });
  });

  constructor() {
    const timer = setInterval(() => this.now.set(Date.now()), 60_000);
    this.destroyRef.onDestroy(() => clearInterval(timer));
    void this.init();
  }

  async init(): Promise<void> {
    await this.loadReports();
    const lookups = await this.lookupService.ensureLoaded();
    this.provinces.set(lookups.provinces);
    await this.onProvinceChange(this.selectedProvinceId());
  }

  async loadReports(): Promise<void> {
    this.loading.set(true);
    try {
      const data = await firstValueFrom(this.http.get<MainRecordRow[]>('/api/crash-reports'));
      this.rows.set(data);
    } finally {
      this.loading.set(false);
    }
  }

  toggleUserMenu(): void {
    this.userMenuOpen.update(v => !v);
  }

  closeUserMenu(): void {
    this.userMenuOpen.set(false);
  }

  logout(): void {
    this.userMenuOpen.set(false);
    this.auth.logout();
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
    this.gpsError.set(null);
  }

  onEscape(): void {
    if (this.showCreate()) this.closeCreate();
    else this.closeUserMenu();
  }

  resetFilters(): void {
    this.statusFilter.set('ALL');
    this.searchQuery.set('');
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
          const list = await this.lookupService.getNearestOffices(pos.coords.latitude, pos.coords.longitude);
          this.nearestOffices.set(list);
          if (list.length === 0) this.gpsError.set('No stations found near your location.');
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
    return row.status === 'New' || row.status === 'Incomplete';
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