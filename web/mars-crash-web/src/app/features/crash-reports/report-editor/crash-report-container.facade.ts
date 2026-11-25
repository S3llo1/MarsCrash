import { Injectable, computed, effect, inject, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { LookupService } from '../../../core/services/lookup.service';
import { SectionCode } from '../../../core/models/mars-crash.models';
import { CrashReportStore } from '../store/crash-report.store';
import { DialogService } from '../../../core/ui/dialog.service';

export type ExpiryTone = 'ok' | 'warn' | 'danger';

@Injectable()
export class CrashReportContainerFacade {
  readonly store = inject(CrashReportStore);
  readonly auth = inject(AuthService);
  private readonly lookup = inject(LookupService);
  private readonly router = inject(Router);
  private readonly dialog = inject(DialogService);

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
    // Store messages → central popups (saves, submit, cancel, uploads, failures)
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