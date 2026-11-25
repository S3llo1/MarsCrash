import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AdminApiService } from '@core/api/admin-api.service';
import { CrashReportApiService } from '@core/api/crash-report-api.service';
import { problemMessage } from '@core/api/problem-message';
import { AuthService } from '@core/auth/auth.service';
import { CrashReportDetail, ReportAttachment, SectionCode } from '@core/models/mars-crash.models';
import {
  ReviewQueueItem, ReviewQueuePage, ReviewStatus, ReviewSubmitter, SubmitterKind,
} from '@core/models/admin.models';
import { ReportEventsService } from '@core/realtime/report-events.service';
import { DialogService } from '@core/ui/dialog.service';
import { ToastService } from '@core/ui/toast.service';

export const REVIEW_SECTIONS: { code: SectionCode; title: string }[] = [
  { code: 'A', title: 'Header & location' },
  { code: 'B', title: 'Vehicles & damage' },
  { code: 'C', title: 'Drivers & passengers' },
  { code: 'D', title: 'Environment & sketch' },
  { code: 'E', title: 'Pedestrians' },
  { code: 'F', title: 'Factors & witnesses' },
  { code: 'G', title: 'Uploads & official use' },
];

/** Categories a reviewer may add (signatures belong to the officials who sign page 4). */
export const UPLOAD_CATEGORIES = [
  { value: 'ScannedCr1Report', label: 'Scanned CR1 report' },
  { value: 'AppendixSheet', label: 'Appendix sheet' },
  { value: 'VehicleDamagePhoto', label: 'Vehicle damage photo' },
  { value: 'LicenceOrIdCopy', label: 'Licence or ID copy' },
  { value: 'CertifiedCopy', label: 'Certified copy' },
  { value: 'Other', label: 'Other document' },
];

interface SectionNote { on: boolean; note: string; }

/**
 * Report review: the queue of submissions in the admin's area (filter by citizen / officer and by officer),
 * a summary of what was captured, the attachments with previews, uploads, the full CR1 form, and the decision:
 * verify (final) or return to the submitter with notes.
 */
@Injectable()
export class ReviewReportsFacade {
  private readonly admin = inject(AdminApiService);
  private readonly reportsApi = inject(CrashReportApiService);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(DialogService);
  private readonly toast = inject(ToastService);
  private readonly realtime = inject(ReportEventsService);

  readonly sections = REVIEW_SECTIONS;
  readonly uploadCategories = UPLOAD_CATEGORIES;
  readonly pageSizes = [15, 25, 50];

  // ── Queue ──
  readonly status = signal<ReviewStatus>('Submitted');
  readonly submittedBy = signal<SubmitterKind>('All');
  readonly officerId = signal<string | null>(null);
  readonly search = signal('');
  readonly page = signal(1);
  readonly pageSize = signal(15);
  readonly data = signal<ReviewQueuePage | null>(null);
  readonly loading = signal(true);
  readonly submitters = signal<ReviewSubmitter[]>([]);

  readonly items = computed(() => this.data()?.items ?? []);
  readonly counts = computed(() => this.data()?.counts ?? { awaitingReview: 0, returned: 0, reworkOverdue: 0, verified: 0 });
  readonly total = computed(() => this.data()?.total ?? 0);
  readonly pageCount = computed(() => Math.max(1, Math.ceil(this.total() / this.pageSize())));

  // ── Selected report ──
  readonly selectedId = signal<string | null>(null);
  readonly selected = computed<ReviewQueueItem | null>(() => this.items().find(i => i.id === this.selectedId()) ?? null);
  readonly detail = signal<CrashReportDetail | null>(null);
  readonly detailLoading = signal(false);
  readonly thumbs = signal<Record<string, string>>({});

  /** Nobody reviews a report they captured or submitted (the API refuses too). */
  readonly isOwnReport = computed(() => {
    const me = this.auth.user()?.id;
    const s = this.selected();
    return !!me && !!s && s.submittedByUserId === me;
  });
  readonly canDecide = computed(() => this.selected()?.status === 'Submitted' && !this.isOwnReport());
  readonly blockers = computed(() => this.detail()?.submitBlockers ?? []);
  readonly savedSections = computed(
    () => new Set((this.detail()?.sectionProgress ?? []).filter(p => p.isSaved).map(p => p.section)),
  );
  readonly earlierNotes = computed(() =>
    [...(this.detail()?.reviewNotes ?? [])].sort((a, b) => b.round - a.round || (a.section ?? '').localeCompare(b.section ?? '')),
  );

  // ── Attachment preview, full form, upload ──
  readonly preview = signal<{ att: ReportAttachment; url: string } | null>(null);
  readonly rejectingId = signal<string | null>(null);
  readonly rejectReason = signal('');
  readonly fullFormUrl = signal<string | null>(null);
  readonly fullFormLoading = signal(false);
  readonly uploadCategory = signal('ScannedCr1Report');
  readonly uploading = signal(false);

  // ── Decision ──
  readonly busy = signal(false);
  readonly returnOpen = signal(false);
  readonly returnReason = signal('');
  readonly sectionNotes = signal<Record<SectionCode, SectionNote>>(this.emptyNotes());

  private searchTimer: ReturnType<typeof setTimeout> | null = null;
  private liveTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    const destroyRef = inject(DestroyRef);
    destroyRef.onDestroy(() => {
      if (this.searchTimer) clearTimeout(this.searchTimer);
      if (this.liveTimer) clearTimeout(this.liveTimer);
      this.releaseFiles();
    });

    // Live: new submissions, resubmissions and decisions by other admins refresh the queue in place.
    this.realtime.changes$.pipe(takeUntilDestroyed()).subscribe(e => {
      if (!['Submitted', 'Verified', 'Returned', 'AttachmentUploaded', 'Cancelled'].includes(e.change)) return;
      if (this.liveTimer) clearTimeout(this.liveTimer);
      this.liveTimer = setTimeout(() => {
        void this.loadQueue(true);
        if (e.id === this.selectedId() && !this.busy()) void this.loadDetail(e.id, true);
      }, 400);
    });

    // Periodic quiet refresh as well (every 30 s while the tab is visible), so the queue never goes stale.
    const poll = setInterval(() => {
      if (document.visibilityState === 'visible' && !this.loading() && !this.busy()) void this.loadQueue(true);
    }, 30_000);
    destroyRef.onDestroy(() => clearInterval(poll));

    void this.loadQueue();
    void this.loadSubmitters();
  }

  // ── Queue actions ──
  setStatus(status: ReviewStatus): void {
    if (status === this.status()) return;
    this.status.set(status);
    this.page.set(1);
    void this.loadQueue();
    void this.loadSubmitters();
  }

  setSubmittedBy(kind: SubmitterKind): void {
    if (kind === this.submittedBy()) return;
    this.submittedBy.set(kind);
    if (kind !== 'Officer') this.officerId.set(null);
    this.page.set(1);
    void this.loadQueue();
  }

  setOfficer(id: string): void {
    this.officerId.set(id || null);
    this.page.set(1);
    void this.loadQueue();
  }

  setSearch(value: string): void {
    this.search.set(value);
    if (this.searchTimer) clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => { this.page.set(1); void this.loadQueue(); }, value ? 300 : 0);
  }

  goToPage(page: number): void {
    const next = Math.min(Math.max(1, page), this.pageCount());
    if (next === this.page()) return;
    this.page.set(next);
    void this.loadQueue();
  }

  setPageSize(size: number): void {
    this.pageSize.set(size);
    this.page.set(1);
    void this.loadQueue();
  }

  async loadQueue(quiet = false): Promise<void> {
    if (!quiet) this.loading.set(true);
    try {
      const page = await this.admin.reviewQueue({
        status: this.status(), submittedBy: this.submittedBy(), officerId: this.officerId(),
        search: this.search(), page: this.page(), pageSize: this.pageSize(),
      });
      this.data.set(page);
      this.page.set(page.page);
      // Keep the selection when it is still listed; otherwise open the first report.
      const keep = page.items.find(i => i.id === this.selectedId());
      if (!keep) this.select(page.items[0]?.id ?? null);
    } catch (err) {
      if (!quiet) await this.dialog.error('Could not load the review queue', problemMessage(err));
    } finally {
      this.loading.set(false);
    }
  }

  private async loadSubmitters(): Promise<void> {
    try {
      this.submitters.set(await this.admin.reviewSubmitters(this.status()));
    } catch {
      this.submitters.set([]);
    }
  }

  // ── Selection ──
  select(id: string | null): void {
    if (id === this.selectedId() && this.detail()) return;
    this.selectedId.set(id);
    this.returnOpen.set(false);
    this.returnReason.set('');
    this.sectionNotes.set(this.emptyNotes());
    this.rejectingId.set(null);
    this.releaseFiles();
    this.detail.set(null);
    if (id) void this.loadDetail(id);
  }

  private async loadDetail(id: string, quiet = false): Promise<void> {
    if (!quiet) this.detailLoading.set(true);
    try {
      const detail = await this.reportsApi.getReportById(id);
      if (this.selectedId() !== id) return;
      this.detail.set(detail);
      void this.loadThumbs(detail);
    } catch (err) {
      if (!quiet) await this.dialog.error('Could not open the report', problemMessage(err));
    } finally {
      this.detailLoading.set(false);
    }
  }

  /** Small previews for photos; PDFs and other files open on demand. */
  private async loadThumbs(detail: CrashReportDetail): Promise<void> {
    const images = detail.attachments.filter(a => a.contentType.startsWith('image/') && !this.thumbs()[a.id]);
    for (const att of images) {
      try {
        const blob = await this.admin.attachmentFile(detail.id, att.id);
        if (this.selectedId() !== detail.id) return;
        this.thumbs.update(t => ({ ...t, [att.id]: URL.createObjectURL(blob) }));
      } catch {
        // A missing file shows the generic tile.
      }
    }
  }

  // ── Attachments ──
  async openAttachment(att: ReportAttachment): Promise<void> {
    const id = this.selectedId();
    if (!id) return;
    const cached = this.thumbs()[att.id];
    if (cached) { this.preview.set({ att, url: cached }); return; }
    try {
      const url = URL.createObjectURL(await this.admin.attachmentFile(id, att.id));
      this.thumbs.update(t => ({ ...t, [att.id]: url }));
      this.preview.set({ att, url });
    } catch (err) {
      await this.dialog.error('Could not open the file', problemMessage(err));
    }
  }

  closePreview(): void {
    this.preview.set(null);
  }

  async reviewAttachment(att: ReportAttachment, approve: boolean): Promise<void> {
    if (!approve && !this.rejectReason().trim()) {
      this.rejectingId.set(att.id);
      return;
    }
    try {
      await this.admin.reviewAttachment(att.id, { approve, rejectionReason: approve ? null : this.rejectReason().trim() });
      this.toast.success(approve ? 'Attachment verified' : 'Attachment rejected');
      this.rejectingId.set(null);
      this.rejectReason.set('');
      if (this.preview()?.att.id === att.id) this.preview.set(null);
      await this.loadDetail(this.selectedId()!, true);
      void this.loadQueue(true);
    } catch (err) {
      await this.dialog.error('Could not update the attachment', problemMessage(err));
    }
  }

  async upload(file: File | null | undefined): Promise<void> {
    const id = this.selectedId();
    if (!file || !id || this.uploading()) return;
    this.uploading.set(true);
    try {
      await this.reportsApi.uploadAttachment(id, file, file.name, this.uploadCategory());
      this.toast.success(`${file.name} added to the report`);
      await this.loadDetail(id, true);
      void this.loadQueue(true);
    } catch (err) {
      await this.dialog.error('Upload failed', problemMessage(err));
    } finally {
      this.uploading.set(false);
    }
  }

  // ── Full CR1 form (the same PDF the station prints) ──
  async openFullForm(): Promise<void> {
    const id = this.selectedId();
    if (!id || this.fullFormLoading()) return;
    this.fullFormLoading.set(true);
    try {
      const blob = await this.reportsApi.downloadPdfBlob(id, false);
      this.closeFullForm();
      this.fullFormUrl.set(URL.createObjectURL(blob));
    } catch (err) {
      await this.dialog.error('Could not build the CR1 form', problemMessage(err));
    } finally {
      this.fullFormLoading.set(false);
    }
  }

  closeFullForm(): void {
    const url = this.fullFormUrl();
    if (url) URL.revokeObjectURL(url);
    this.fullFormUrl.set(null);
  }

  // ── Decision ──
  async verify(): Promise<void> {
    const item = this.selected();
    if (!item || !this.canDecide() || this.busy()) return;
    const ok = await this.dialog.confirm({
      title: `Verify ${item.marsId}?`,
      text: 'The report becomes final and locked. Only a Rule 31 cancellation or a Rule 29 fatal update can change it afterwards.',
      confirmText: 'Verify report',
      cancelText: 'Not yet',
    });
    if (!ok) return;
    await this.decide(() => this.admin.verifyReport(item.id), `${item.marsId} verified`);
  }

  toggleSectionNote(code: SectionCode): void {
    this.sectionNotes.update(n => ({ ...n, [code]: { ...n[code], on: !n[code].on } }));
  }

  setSectionNote(code: SectionCode, note: string): void {
    this.sectionNotes.update(n => ({ ...n, [code]: { ...n[code], note } }));
  }

  async sendBack(): Promise<void> {
    const item = this.selected();
    if (!item || !this.canDecide() || this.busy()) return;
    const reason = this.returnReason().trim();
    if (!reason) {
      await this.dialog.warning('Say what needs fixing', 'The submitter sees this reason at the top of the report.');
      return;
    }
    const notes = this.sections
      .map(s => ({ section: s.code, ...this.sectionNotes()[s.code] }))
      .filter(n => n.on && n.note.trim())
      .map(n => ({ section: n.section, note: n.note.trim() }));
    const who = item.submittedByName ?? (item.submittedByCitizen ? 'the citizen' : 'the officer');
    await this.decide(() => this.admin.returnReport(item.id, { reason, notes }), `${item.marsId} returned to ${who}`);
  }

  private async decide(call: () => Promise<unknown>, done: string): Promise<void> {
    this.busy.set(true);
    try {
      await call();
      this.toast.success(done);
      // Move on to the next report in the queue.
      const list = this.items();
      const index = list.findIndex(i => i.id === this.selectedId());
      const next = list[index + 1] ?? list[index - 1] ?? null;
      this.select(next?.id ?? null);
      await this.loadQueue(true);
    } catch (err) {
      await this.dialog.error('Could not record the decision', problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  // ── Helpers ──
  sectionNotesFor(code: SectionCode): string[] {
    return (this.detail()?.reviewNotes ?? []).filter(n => n.section === code).map(n => `Round ${n.round}: ${n.note}`);
  }

  private emptyNotes(): Record<SectionCode, SectionNote> {
    return Object.fromEntries(REVIEW_SECTIONS.map(s => [s.code, { on: false, note: '' }])) as Record<SectionCode, SectionNote>;
  }

  private releaseFiles(): void {
    for (const url of Object.values(this.thumbs())) URL.revokeObjectURL(url);
    this.thumbs.set({});
    this.preview.set(null);
    this.closeFullForm();
  }
}
