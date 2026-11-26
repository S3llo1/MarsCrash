import { Injectable, computed, inject, signal } from '@angular/core';
import { AuthService } from '@core/auth/auth.service';
import { AnalyticsSummary, PendingAttachment, StationTransfer } from '@core/models/admin.models';
import { MainRecordRow } from '@core/models/mars-crash.models';
import { AdminApiService } from '@core/api/admin-api.service';
import { CrashReportApiService } from '@core/api/crash-report-api.service';

export type Period = 7 | 30 | 365;

const DAY = 86_400_000;
const DRAFT_STATUSES = ['New', 'Incomplete'];

export const PROVINCES: Record<string, string> = {
  GP: 'Gauteng', WC: 'Western Cape', KZN: 'KwaZulu-Natal', EC: 'Eastern Cape', FS: 'Free State',
  LP: 'Limpopo', MP: 'Mpumalanga', NC: 'Northern Cape', NW: 'North West',
};

export interface DayBar { label: string; submitted: number; draft: number; total: number }
export interface Activity { ref: string; reportId: string; text: string; at: string; tone: 'ok' | 'warn' | 'muted' }

/**
 * Shared state for every admin screen. Provided once by the admin shell, so the sidebar badges,
 * the command centre and the queues all read the same lists and stay in step after an action.
 */
@Injectable()
export class AdminStore {
  private readonly adminApi = inject(AdminApiService);
  private readonly reportsApi = inject(CrashReportApiService);
  private readonly auth = inject(AuthService);

  readonly attachments = signal<PendingAttachment[]>([]);
  readonly transfers = signal<StationTransfer[]>([]);
  readonly reports = signal<MainRecordRow[]>([]);
  readonly analytics = signal<AnalyticsSummary | null>(null);
  readonly loaded = signal(false);
  /** Submissions waiting for an admin's review (admins only; 0 for officers). */
  readonly reviewCount = signal(0);
  readonly period = signal<Period>(30);

  // ───────────── Queue badges ─────────────
  readonly pendingCount = computed(() => this.attachments().length);
  readonly transferCount = computed(() => this.transfers().length);
  readonly oldestPendingDays = computed(() => {
    const first = this.attachments()[0];
    return first ? Math.floor((Date.now() - Date.parse(first.createdAtUtc)) / DAY) : 0;
  });

  // ───────────── Drafts close to the 72h limit ─────────────
  readonly expiringDrafts = computed(() =>
    this.reports()
      .filter(r => DRAFT_STATUSES.includes(r.status) && !!r.expiresAtUtc)
      .sort((a, b) => Date.parse(a.expiresAtUtc!) - Date.parse(b.expiresAtUtc!)),
  );

  // ───────────── Period figures ─────────────
  readonly inPeriod = computed(() => {
    const from = Date.now() - this.period() * DAY;
    return this.reports().filter(r => Date.parse(r.createdAtUtc) >= from);
  });

  readonly kpis = computed(() => {
    const list = this.inPeriod();
    return {
      total: list.length,
      submitted: list.filter(r => r.status === 'Submitted').length,
      drafts: list.filter(r => DRAFT_STATUSES.includes(r.status)).length,
      fatalities: this.analytics()?.totalFatalities ?? 0,
      chocor: this.analytics()?.chocorEscalations ?? 0,
    };
  });

  /** Last 7 days, or weeks for the longer periods, so the chart never has hundreds of bars. */
  readonly bars = computed<DayBar[]>(() => {
    const period = this.period();
    const bucketDays = period === 7 ? 1 : period === 30 ? 3 : 30;
    const buckets = Math.ceil(period / bucketDays);
    const today = startOfDay(Date.now());

    return Array.from({ length: buckets }, (_, i) => {
      const end = today + DAY - (buckets - 1 - i) * bucketDays * DAY;
      const start = end - bucketDays * DAY;
      const inBucket = this.reports().filter(r => {
        const t = Date.parse(r.createdAtUtc);
        return t >= start && t < end;
      });
      const submitted = inBucket.filter(r => r.status === 'Submitted').length;
      const draft = inBucket.filter(r => DRAFT_STATUSES.includes(r.status)).length;
      return { label: barLabel(start, bucketDays), submitted, draft, total: inBucket.length };
    });
  });

  readonly barMax = computed(() => Math.max(1, ...this.bars().map(b => b.total)));

  readonly byProvince = computed(() => {
    const counts = new Map<string, number>();
    for (const r of this.inPeriod()) {
      const code = r.marsId.split('-')[0];
      counts.set(code, (counts.get(code) ?? 0) + 1);
    }
    const max = Math.max(1, ...counts.values());
    return Object.entries(PROVINCES)
      .map(([code, name]) => ({ code, name, count: counts.get(code) ?? 0 }))
      .sort((a, b) => b.count - a.count || a.name.localeCompare(b.name))
      .map(p => ({ ...p, pct: Math.round((p.count / max) * 100) }));
  });

  readonly activeProvinces = computed(() => this.byProvince().filter(p => p.count > 0));
  readonly quietProvinces = computed(() => this.byProvince().filter(p => p.count === 0).map(p => p.name));

  /** Built from what the API already returns: report updates plus uploads waiting for review. */
  readonly activity = computed<Activity[]>(() => {
    const fromReports: Activity[] = this.reports().map(r => ({
      ref: r.marsId,
      reportId: r.id,
      at: r.updatedAtUtc,
      text: r.status === 'Submitted' ? 'Submitted and locked'
        : r.status === 'Cancelled' ? 'Cancelled'
        : r.status === 'Expired' ? 'Draft expired'
        : `Draft updated · ${r.savedSections} of ${r.totalSections} sections`,
      tone: r.status === 'Submitted' ? 'ok' : DRAFT_STATUSES.includes(r.status) ? 'warn' : 'muted',
    }));
    const fromUploads: Activity[] = this.attachments().map(a => ({
      ref: a.marsId,
      reportId: a.crashReportId,
      at: a.createdAtUtc,
      text: `${humanise(a.category)} uploaded · waiting for review`,
      tone: 'warn',
    }));
    return [...fromReports, ...fromUploads].sort((a, b) => Date.parse(b.at) - Date.parse(a.at)).slice(0, 8);
  });

  // ───────────── Loading ─────────────
  async load(): Promise<void> {
    const [attachments, transfers, reports, analytics] = await Promise.allSettled([
      this.adminApi.pendingAttachments(),
      this.adminApi.pendingTransfers(),
      this.reportsApi.getReports(),
      this.adminApi.analytics(),
    ]);
    if (attachments.status === 'fulfilled') this.attachments.set(attachments.value);
    if (transfers.status === 'fulfilled') this.transfers.set(transfers.value);
    if (reports.status === 'fulfilled') this.reports.set(reports.value);
    if (analytics.status === 'fulfilled') this.analytics.set(analytics.value);
    this.loaded.set(true);
    if (this.auth.isAdmin()) {
      try {
        const q = await this.adminApi.reviewQueue({ status: 'Submitted', submittedBy: 'All', page: 1, pageSize: 1 });
        this.reviewCount.set(q.counts.awaitingReview);
      } catch {
        this.reviewCount.set(0);
      }
    }
  }

  removeAttachment(id: string): void {
    this.attachments.update(list => list.filter(a => a.id !== id));
  }

  removeTransfer(id: string): void {
    this.transfers.update(list => list.filter(t => t.id !== id));
  }
}

// ───────────── Helpers ─────────────
function startOfDay(ms: number): number {
  const d = new Date(ms);
  d.setHours(0, 0, 0, 0);
  return d.getTime();
}

function barLabel(start: number, bucketDays: number): string {
  const d = new Date(start);
  if (bucketDays === 1) return d.toLocaleDateString('en-ZA', { weekday: 'short' });
  if (bucketDays >= 28) return d.toLocaleDateString('en-ZA', { month: 'short' });
  return d.toLocaleDateString('en-ZA', { day: 'numeric', month: 'short' });
}

/** 'ScannedCr1Report' → 'Scanned CR1 report', 'AccidentSketch' → 'Accident sketch'. */
export function humanise(code: string): string {
  const words = code.replace(/([a-z0-9])([A-Z])/g, '$1 $2').split(' ')
    .map(w => (w.toLowerCase() === 'cr1' ? 'CR1' : w.toLowerCase()));
  const text = words.join(' ');
  return text.charAt(0).toUpperCase() + text.slice(1);
}

export function timeLeft(iso: string): string {
  const ms = Date.parse(iso) - Date.now();
  if (ms <= 0) return 'expired';
  const h = Math.floor(ms / 3_600_000);
  return h >= 24 ? `${Math.floor(h / 24)}d ${h % 24}h left` : `${h}h left`;
}

export function ago(iso: string): string {
  const mins = Math.floor((Date.now() - Date.parse(iso)) / 60_000);
  if (mins < 1) return 'just now';
  if (mins < 60) return `${mins}m ago`;
  const h = Math.floor(mins / 60);
  if (h < 24) return `${h}h ago`;
  const d = Math.floor(h / 24);
  return d === 1 ? '1 day ago' : `${d} days ago`;
}
