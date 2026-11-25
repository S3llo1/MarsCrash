import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { ReportEventsService } from '@core/realtime/report-events.service';
import { ReportChangedEvent } from '@core/models/mars-crash.models';
import { Router } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { LookupService } from '@core/api/lookup.service';
import { SectionCode } from '@core/models/mars-crash.models';
import { CrashReportStore } from '../data-access/crash-report.store';
import { DialogService } from '@core/ui/dialog.service';

export type ExpiryTone = 'ok' | 'warn' | 'danger';

@Injectable()
export class CrashReportContainerFacade {
  readonly store = inject(CrashReportStore);
  readonly auth = inject(AuthService);
  private readonly lookup = inject(LookupService);
  private readonly router = inject(Router);
  private readonly dialog = inject(DialogService);
  private readonly realtime = inject(ReportEventsService);

  /** The latest change someone else made to this report while it is open (null = none). */
  readonly externalChange = signal<ReportChangedEvent | null>(null);
  readonly reloading = signal(false);

  readonly externalChangeText = computed(() => {
    const e = this.externalChange();
    if (!e) return null;
    const what: Record<ReportChangedEvent['change'], string> = {
      Created: 'created this report',
      SectionSaved: 'saved changes to this report',
      Submitted: 'submitted this report',
      Cancelled: 'cancelled this report',
      DraftExtended: 'extended this draft',
      FatalUpdated: 'updated a casualty to fatal',
      AttachmentUploaded: 'added an attachment',
      Verified: 'verified this report',
      Returned: 'returned this report for corrections',
    };
    return `Someone else ${what[e.change] ?? 'changed this report'}.`;
  });

  readonly sections: Array<{ code: SectionCode; title: string }> = [
    { code: 'A', title: 'Header & Location' },
    { code: 'B', title: 'Vehicles & Damage' },
    { code: 'C', title: 'Drivers & Passengers' },
    { code: 'D', title: 'Environment & Sketch' },
    { code: 'E', title: 'Pedestrians (P/Q)' },
    { code: 'F', title: 'Factors & Witnesses' },
    { code: 'G', title: 'Uploads, Official & Submit' },
  ];

  private readonly hoursLeft = computed(() => {
    const exp = this.store.report()?.expiresAtUtc;
    if (!exp) return null;
    return Math.max(0, Math.floor((new Date(exp).getTime() - Date.now()) / 3600000));
  });

  readonly expiryLabel = computed(() => {
    const hrs = this.hoursLeft();
    if (hrs === null) return null;
    return `${Math.floor(hrs / 24)}d ${hrs % 24}h left`;
  });

  readonly expiryTone = computed<ExpiryTone>(() => {
    const hrs = this.hoursLeft() ?? Infinity;
    if (hrs < 6) return 'danger';
    if (hrs < 24) return 'warn';
    return 'ok';
  });

  constructor() {
    // Live: another officer (or the phone) changed this report while it is open.
    this.realtime.changes$
      .pipe(
        filter(e => e.id === this.store.report()?.id),
        filter(e => !e.byUserId || e.byUserId !== this.auth.user()?.id),
        takeUntilDestroyed(),
      )
      .subscribe(e => this.externalChange.set(e));

    // Store messages → central popups (submit, cancel, uploads, failures); section saves use a toast.
    effect(() => {
      const msg = this.store.bannerMessage();
      if (msg) untracked(() => void this.dialog.success(msg));
    });
    effect(() => {
      const err = this.store.error();
      if (err) untracked(() => void this.dialog.error('Something went wrong', err));
    });
  }

  async init(reportId: string): Promise<void> {
    await this.lookup.ensureLoaded();
    await this.store.load(reportId);
  }

  /**
   * Before leaving the report (back to the list, a header link, browser back): asks when any section has
   * unsaved changes. A signed-out officer is let through, as they could not save anyway.
   */
  async confirmLeave(): Promise<boolean> {
    const dirty = this.store.dirtySections();
    if (dirty.length === 0 || !this.auth.isAuthenticated()) return true;
    const list = [...dirty].sort().join(', ');
    const leave = await this.dialog.confirm({
      kind: 'warning',
      title: dirty.length === 1 ? `Section ${list} has unsaved changes` : `Sections ${list} have unsaved changes`,
      text: 'If you leave this report now, those changes are lost. Stay and save each section first to keep them.',
      confirmText: 'Leave without saving',
      cancelText: 'Stay',
    });
    if (leave) for (const s of dirty) this.store.clearDirty(s);
    return leave;
  }

  /** Loads the latest version. Unsaved sections are lost, so it asks first when there are any. */
  async reloadLatest(): Promise<void> {
    const id = this.store.report()?.id;
    if (!id || this.reloading()) return;
    if (this.store.dirtySections().length > 0) {
      const ok = await this.dialog.confirm({
        kind: 'warning',
        title: 'Load the latest version?',
        text: 'Your unsaved changes in this report will be replaced by the version that was just saved.',
        confirmText: 'Load latest',
        cancelText: 'Keep editing',
      });
      if (!ok) return;
    }
    this.reloading.set(true);
    try {
      await this.store.load(id);
      this.externalChange.set(null);
    } finally {
      this.reloading.set(false);
    }
  }

  async selectSection(code: SectionCode): Promise<void> {
    const current = this.store.activeSection();
    if (current === code) return;

    if (this.store.dirtySections().includes(current)) {
      const leave = await this.dialog.confirm({
        kind: 'warning',
        title: `Leave Section ${current} without saving?`,
        text: 'Your changes in this section will be lost. Save first if you want to keep them.',
        confirmText: 'Leave without saving',
        cancelText: 'Stay',
      });
      if (!leave) return;
      this.store.clearDirty(current);
    }

    this.store.setActiveSection(code);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  backToGrid(): void {
    void this.router.navigate(['/reports']);
  }
}