import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { DialogService } from '../../../core/ui/dialog.service';
import { AdminApiService, problemMessage } from '../../../core/services/admin-api.service';
import { LookupService } from '../../../core/services/lookup.service';
import { AdminUser, AssignableRole, ROLE_LABELS, ScopeLevel, UserFilter } from '../../../core/models/admin.models';

interface Option { id: string; name: string }
interface RoleCard { role: AssignableRole; label: string; hint: string; scope: ScopeLevel; adminOnly: boolean }

const PAGE_SIZE = 20;

/** Officers work a station, district admins a district, national admins everything. */
const ROLE_CARDS: RoleCard[] = [
  { role: 'Officer', label: 'Officer', hint: 'Station reports', scope: 'Station', adminOnly: false },
  { role: 'DistrictAdmin', label: 'District admin', hint: 'Manage a district', scope: 'District', adminOnly: true },
  { role: 'NationalAdmin', label: 'National admin', hint: 'Everything', scope: 'National', adminOnly: true },
];

const FILTERS: { id: UserFilter; label: string }[] = [
  { id: 'all', label: 'All' },
  { id: 'needs-office', label: 'Needs office' },
  { id: 'officers', label: 'Officers' },
  { id: 'admins', label: 'Admins' },
  { id: 'locked', label: 'Locked out' },
];

@Component({
  selector: 'app-admin-users',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './users.component.html',
  styleUrl: './users.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersComponent implements OnInit {
  private readonly api = inject(AdminApiService);
  private readonly lookup = inject(LookupService);
  private readonly dialog = inject(DialogService);
  readonly auth = inject(AuthService);

  readonly filters = FILTERS;
  readonly roleLabels = ROLE_LABELS;

  // ───────────── List ─────────────
  readonly users = signal<AdminUser[]>([]);
  readonly total = signal(0);
  readonly page = signal(1);
  readonly filter = signal<UserFilter>('all');
  readonly search = signal('');
  readonly loading = signal(true);
  readonly pageCount = computed(() => Math.max(1, Math.ceil(this.total() / PAGE_SIZE)));
  readonly rangeText = computed(() => {
    if (!this.total()) return 'No users';
    const from = (this.page() - 1) * PAGE_SIZE + 1;
    return `${from}–${Math.min(from + PAGE_SIZE - 1, this.total())} of ${this.total()}`;
  });
  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  // ───────────── Access panel ─────────────
  readonly selected = signal<AdminUser | null>(null);
  readonly role = signal<AssignableRole>('Officer');
  readonly provinceId = signal('');
  readonly districtId = signal('');
  readonly officeId = signal('');
  readonly districts = signal<Option[]>([]);
  readonly offices = signal<Option[]>([]);
  readonly saving = signal(false);

  readonly provinces = computed<Option[]>(() =>
    (this.lookup.lookups()?.provinces ?? []).map(p => ({ id: String(p.id), name: p.name })));

  readonly roleCards = computed(() =>
    ROLE_CARDS.map(c => ({ ...c, disabled: c.adminOnly && !this.auth.isNationalAdmin() })));

  readonly scope = computed<ScopeLevel>(() => ROLE_CARDS.find(c => c.role === this.role())!.scope);
  readonly needsProvince = computed(() => this.scope() !== 'National');
  readonly needsDistrict = computed(() => this.scope() === 'District' || this.scope() === 'Station');
  readonly needsOffice = computed(() => this.scope() === 'Station');

  readonly formError = computed(() => {
    if (this.needsProvince() && !this.provinceId()) return 'Choose a province.';
    if (this.needsDistrict() && !this.districtId()) return 'Choose a district.';
    if (this.needsOffice() && !this.officeId()) return 'Choose a station.';
    return null;
  });

  ngOnInit(): void {
    void this.lookup.ensureLoaded();
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const res = await this.api.users({ search: this.search(), filter: this.filter(), page: this.page(), pageSize: PAGE_SIZE });
      this.users.set(res.items);
      this.total.set(res.total);
      const sel = this.selected();
      if (sel) this.selected.set(res.items.find(u => u.id === sel.id) ?? sel);
    } catch (err) {
      await this.dialog.error('Could not load users', problemMessage(err));
    } finally {
      this.loading.set(false);
    }
  }

  setFilter(f: UserFilter): void {
    if (this.filter() === f) return;
    this.filter.set(f);
    this.page.set(1);
    void this.load();
  }

  onSearch(value: string): void {
    this.search.set(value);
    if (this.searchTimer) clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => { this.page.set(1); void this.load(); }, 350);
  }

  goTo(page: number): void {
    if (page < 1 || page > this.pageCount()) return;
    this.page.set(page);
    void this.load();
  }

  // ───────────── Panel ─────────────
  async open(u: AdminUser): Promise<void> {
    this.selected.set(u);
    const startRole: AssignableRole = u.role && u.role !== 'Citizen' ? u.role : 'Officer';
    this.role.set(startRole);
    this.provinceId.set(u.provinceId != null ? String(u.provinceId) : '');
    this.districtId.set('');
    this.officeId.set('');
    this.districts.set([]);
    this.offices.set([]);

    if (u.provinceId != null) {
      await this.loadDistricts(String(u.provinceId));
      if (u.districtId) {
        this.districtId.set(u.districtId);
        await this.loadOffices(u.districtId);
        if (u.authorityOfficeId) this.officeId.set(u.authorityOfficeId);
      }
    }
  }

  close(): void {
    this.selected.set(null);
  }

  pickRole(card: { role: AssignableRole; disabled: boolean }): void {
    if (!card.disabled) this.role.set(card.role);
  }

  async onProvince(id: string): Promise<void> {
    this.provinceId.set(id);
    this.districtId.set('');
    this.officeId.set('');
    this.offices.set([]);
    await this.loadDistricts(id);
  }

  async onDistrict(id: string): Promise<void> {
    this.districtId.set(id);
    this.officeId.set('');
    await this.loadOffices(id);
  }

  async save(): Promise<void> {
    const user = this.selected();
    if (!user || this.formError() || this.saving()) return;

    this.saving.set(true);
    try {
      await this.api.assignOffice(user.id, {
        role: this.role(),
        scopeLevel: this.scope(),
        provinceId: this.needsProvince() ? Number(this.provinceId()) : null,
        districtId: this.needsDistrict() ? this.districtId() : null,
        authorityOfficeId: this.needsOffice() ? this.officeId() : null,
      });
      void this.dialog.success('Access saved', `${this.displayName(user)} is now ${ROLE_LABELS[this.role()]}. It applies at their next sign-in.`);
      await this.load();
    } catch (err) {
      await this.dialog.error('Could not save access', problemMessage(err));
    } finally {
      this.saving.set(false);
    }
  }

  // ───────────── Display helpers ─────────────
  displayName(u: AdminUser): string {
    return [u.firstName, u.lastName].filter(Boolean).join(' ') || u.email || 'Unnamed user';
  }

  initial(u: AdminUser): string {
    return this.displayName(u).charAt(0).toUpperCase();
  }

  maskedId(u: AdminUser): string {
    return u.idNumber ? '••••••' + u.idNumber.slice(-4) : '—';
  }

  roleTone(u: AdminUser): string {
    switch (u.role) {
      case 'NationalAdmin': return 'pill--deep';
      case 'DistrictAdmin': return 'pill--green';
      case 'Officer': return 'pill--sage';
      default: return 'pill--grey';
    }
  }

  scopeText(u: AdminUser): string {
    return u.scopeLevel ? (u.scopeLevel === 'National' ? 'National' : u.scopeLevel) : 'Not assigned';
  }

  status(u: AdminUser): { text: string; tone: 'ok' | 'warn' | 'bad' } {
    if (u.isLockedOut) return { text: 'Locked out', tone: 'bad' };
    if (!u.isActivated) return { text: 'Not activated', tone: 'warn' };
    if (!u.scopeLevel) return { text: 'Needs office', tone: 'warn' };
    return { text: 'Active', tone: 'ok' };
  }

  value(e: Event): string {
    return (e.target as HTMLInputElement | HTMLSelectElement).value;
  }

  private async loadDistricts(provinceId: string): Promise<void> {
    if (!provinceId) { this.districts.set([]); return; }
    try {
      const list = await this.lookup.getDistricts(Number(provinceId));
      this.districts.set(list.map(d => ({ id: String(d.id), name: d.name })));
    } catch {
      this.districts.set([]);
    }
  }

  private async loadOffices(districtId: string): Promise<void> {
    if (!districtId) { this.offices.set([]); return; }
    try {
      const list = await this.lookup.getOffices(districtId);
      this.offices.set(list.map(o => ({ id: String(o.id), name: o.name })));
    } catch {
      this.offices.set([]);
    }
  }
}
