import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { AdminApiService } from '@core/api/admin-api.service';
import { LookupService } from '@core/api/lookup.service';
import { problemMessage } from '@core/api/problem-message';
import { AuthService } from '@core/auth/auth.service';
import { AdminOffice, OfficeType } from '@core/models/admin.models';
import { DistrictDto } from '@core/models/mars-crash.models';
import { DialogService } from '@core/ui/dialog.service';

interface OfficeForm {
  id: string | null;
  name: string;
  officeType: OfficeType;
  provinceId: number | null;
  districtId: string;
  latitude: string;
  longitude: string;
}

/** Rows per page offered under the table (same choices as the reports list). */
const PAGE_SIZES = [15, 25, 50] as const;

@Component({
  selector: 'app-admin-stations',
  imports: [DecimalPipe],
  templateUrl: './stations.component.html',
  styleUrl: './stations.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StationsComponent {
  private readonly api = inject(AdminApiService);
  private readonly lookup = inject(LookupService);
  private readonly dialog = inject(DialogService);
  protected readonly auth = inject(AuthService);

  protected readonly provinces = computed(() => this.lookup.lookups()?.provinces ?? []);
  protected readonly types: { value: OfficeType | null; label: string }[] = [
    { value: null, label: 'All types' },
    { value: 'Saps', label: 'SAPS stations' },
    { value: 'Mmt', label: 'Metro police / traffic' },
  ];

  protected readonly search = signal('');
  protected readonly provinceId = signal<number | null>(null);
  protected readonly type = signal<OfficeType | null>(null);
  protected readonly includeInactive = signal(false);
  protected readonly page = signal(1);
  protected readonly rows = signal<AdminOffice[]>([]);
  protected readonly total = signal(0);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly pageSize = signal<number>(25);
  protected readonly pages = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize())));
  protected readonly firstRow = computed(() => (this.total() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1));
  protected readonly lastRow = computed(() => Math.min(this.page() * this.pageSize(), this.total()));
  /** First, last and two either side of the current page; null marks a gap. */
  protected readonly pageNumbers = computed<(number | null)[]>(() => {
    const n = this.pages(), p = this.page();
    const keep = [...new Set([1, n, p - 2, p - 1, p, p + 1, p + 2].filter(x => x >= 1 && x <= n))].sort((a, b) => a - b);
    return keep.flatMap((x, i) => (i > 0 && x - keep[i - 1] > 1 ? [null, x] : [x]));
  });

  protected readonly form = signal<OfficeForm | null>(null);
  protected readonly districts = signal<DistrictDto[]>([]);
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    void this.lookup.ensureLoaded();
    void this.load();
  }

  protected value(e: Event): string {
    return (e.target as HTMLInputElement | HTMLSelectElement).value;
  }

  protected onSearch(term: string): void {
    this.search.set(term);
    if (this.searchTimer) clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => { this.page.set(1); void this.load(); }, 300);
  }

  protected setFilter(apply: () => void): void {
    apply();
    this.page.set(1);
    void this.load();
  }

  protected setPageSize(size: number): void {
    this.pageSize.set(size);
    this.page.set(1);
    void this.load();
  }

  protected goTo(page: number): void {
    this.page.set(Math.min(Math.max(1, page), this.pages()));
    void this.load();
  }

  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const res = await this.api.offices({
        search: this.search(), provinceId: this.provinceId(), type: this.type(),
        includeInactive: this.includeInactive(), page: this.page(), pageSize: this.pageSize(),
      });
      this.rows.set(res.items);
      this.total.set(res.total);
    } catch (err) {
      this.error.set(problemMessage(err, 'Could not load stations.'));
    } finally {
      this.loading.set(false);
    }
  }

  // ── Editor ──
  protected async open(o: AdminOffice | null): Promise<void> {
    this.formError.set(null);
    this.form.set(o
      ? { id: o.id, name: o.name, officeType: o.officeType, provinceId: o.provinceId, districtId: o.districtId,
          latitude: o.latitude?.toString() ?? '', longitude: o.longitude?.toString() ?? '' }
      : { id: null, name: '', officeType: 'Saps', provinceId: this.provinceId(), districtId: '', latitude: '', longitude: '' });
    await this.loadDistricts(this.form()!.provinceId);
  }

  protected close(): void {
    this.form.set(null);
  }

  protected patch(change: Partial<OfficeForm>): void {
    this.form.update(f => (f ? { ...f, ...change } : f));
    this.formError.set(null);
  }

  protected async onProvince(id: number | null): Promise<void> {
    this.patch({ provinceId: id, districtId: '' });
    await this.loadDistricts(id);
  }

  private async loadDistricts(provinceId: number | null): Promise<void> {
    this.districts.set(provinceId ? await this.lookup.getDistricts(provinceId) : []);
  }

  protected async save(): Promise<void> {
    const f = this.form();
    if (!f || this.saving()) return;
    const lat = f.latitude.trim() ? Number(f.latitude) : null;
    const lng = f.longitude.trim() ? Number(f.longitude) : null;
    if (!f.name.trim() || !f.districtId) {
      this.formError.set('Enter a name and choose the municipality.');
      return;
    }
    if ((lat === null) !== (lng === null) || Number.isNaN(lat) || Number.isNaN(lng)) {
      this.formError.set('Enter both latitude and longitude, or neither.');
      return;
    }

    this.saving.set(true);
    try {
      const body = { name: f.name.trim(), officeType: f.officeType, districtId: f.districtId, latitude: lat, longitude: lng };
      if (f.id) await this.api.updateOffice(f.id, body);
      else await this.api.createOffice(body);
      void this.dialog.success(f.id ? 'Station updated' : 'Station added');
      this.close();
      await this.load();
    } catch (err) {
      this.formError.set(problemMessage(err, 'Could not save the station.'));
    } finally {
      this.saving.set(false);
    }
  }

  protected async toggleActive(o: AdminOffice): Promise<void> {
    if (o.isActive) {
      const ok = await this.dialog.confirmDanger({
        title: `Deactivate ${o.name}?`,
        text: 'It stops appearing in station lists and GPS suggestions. Existing reports keep pointing at it, and you can reactivate it later.',
        confirmText: 'Deactivate',
      });
      if (!ok) return;
    }
    try {
      await this.api.setOfficeActive(o.id, !o.isActive);
      await this.load();
    } catch (err) {
      this.error.set(problemMessage(err, 'Could not change the station.'));
    }
  }

  protected mapLink(o: AdminOffice): string | null {
    return o.latitude != null && o.longitude != null
      ? `https://www.openstreetmap.org/?mlat=${o.latitude}&mlon=${o.longitude}#map=16/${o.latitude}/${o.longitude}`
      : null;
  }
}
