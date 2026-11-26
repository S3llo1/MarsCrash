import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { AuthService } from '@core/auth/auth.service';
import { DialogService } from '@core/ui/dialog.service';
import { CrashReportStore } from '@features/crash-reports/data-access/crash-report.store';
import { SectionCode } from '@core/models/mars-crash.models';
import { CrashReportContainerFacade } from '../../crash-report-container.facade';
import { joinDate } from '../form-values';
import { FormIssue, validatePersons, validateSectionA, validateSectionB, validateSectionF, validateSectionG } from '@core/validation/cr1-validators';

export interface OfficialFormModel {
  // Office in which area the crash occurred
  occurredObNumber: string;
  occurredAccidentRegisterNo: string;
  occurredSapsCasNo: string;
  occurredDepartmentName: string;
  dateStampDay: string;
  dateStampMonth: string;
  dateStampYear: string;

  // Inspected by
  inspectedByInitials: string;
  inspectedByRank: string;
  inspectedBySurname: string;
  inspectedByServiceNumber: string;
  capturingNumber: string;
  inspectedComments: string;

  // Office where crash was reported / form is completed
  reportedDepartmentName: string;
  reportedObNumber: string;

  // Completed by
  completedByRole: string;
  completedByInitials: string;
  completedByRank: string;
  completedBySurname: string;
  completedByServiceNumber: string;
  completedDay: string;
  completedMonth: string;
  completedYear: string;
  completedHour: string;
  completedMinute: string;
}

export type SignatureCategory = 'InspectedBySignature' | 'CompletedBySignature';

export interface UploadCategory {
  value: string;
  label: string;
}

@Injectable()
export class SectionGOfficialFacade {
  readonly store = inject(CrashReportStore);
  readonly auth = inject(AuthService);
  private readonly dialog = inject(DialogService);
  /** The report screen around this section: switching sections there checks for unsaved changes. */
  private readonly container = inject(CrashReportContainerFacade, { optional: true });

  // Upload state
  readonly uploadCategories: UploadCategory[] = [
    { value: 'ScannedCr1Report', label: 'Scanned paper CR1 (PDF)' },
    { value: 'AppendixSheet', label: 'Appendix sheet (Rule 18/19)' },
    { value: 'VehicleDamagePhoto', label: 'Vehicle damage photo' },
    { value: 'LicenceOrIdCopy', label: 'Driver licence / ID copy' },
    { value: 'AccidentSketch', label: 'Accident sketch scan' },
  ];
  readonly uploadCategory = signal('ScannedCr1Report');
  readonly uploading = signal(false);

  readonly attachments = computed(() => this.store.report()?.attachments ?? []);
  readonly hasSignature = computed(() => {
    const cats = new Set(this.attachments().map((a: any) => a.category));
    return {
      InspectedBySignature: cats.has('InspectedBySignature'),
      CompletedBySignature: cats.has('CompletedBySignature'),
    } satisfies Record<SignatureCategory, boolean>;
  });

  // Official use
  readonly form = signal<OfficialFormModel>(this.empty());
  readonly savingOfficial = signal(false);

  // Rule 31 cancel
  readonly cancelReason = signal('');
  readonly showCancelBox = signal(false);
  readonly canConfirmCancel = computed(() => this.cancelReason().trim().length >= 5);

  constructor() {
    effect(() => {
      const r = this.store.report();
      if (!r) return;
      untracked(() => {
        // Unsaved typing wins over a reload (e.g. the reload after an upload): never overwrite it.
        if (this.store.dirtySections().includes('G')) return;
        const rev: any = r.officialReview ?? {};
        // The API takes date/time parts but returns them as one timestamp each; show them in SAST, as captured.
        const [sy, sm, sd] = sastParts(rev.officialDateStampUtc);
        const [cy, cm, cd, ch, cmin] = sastParts(rev.completedAtUtc);
        this.form.set({
          occurredObNumber: rev.occurredObNumber ?? '',
          occurredAccidentRegisterNo: rev.occurredAccidentRegisterNo ?? '',
          occurredSapsCasNo: rev.occurredSapsCasNo ?? r.location?.casNumber ?? '',
          occurredDepartmentName: rev.occurredDepartmentName ?? '',
          dateStampDay: sd, dateStampMonth: sm, dateStampYear: sy,
          inspectedByInitials: rev.inspectedByInitials ?? '',
          inspectedByRank: rev.inspectedByRank ?? '',
          inspectedBySurname: rev.inspectedBySurname ?? '',
          inspectedByServiceNumber: rev.inspectedByServiceNumber ?? '',
          capturingNumber: r.location?.capturingNumber ?? '',
          inspectedComments: rev.inspectedComments ?? '',
          reportedDepartmentName: rev.reportedDepartmentName ?? '',
          reportedObNumber: rev.reportedObNumber ?? '',
          completedByRole: rev.completedByRole ?? '',
          completedByInitials: rev.completedByInitials ?? '',
          completedByRank: rev.completedByRank ?? '',
          completedBySurname: rev.completedBySurname ?? '',
          completedByServiceNumber: rev.completedByServiceNumber ?? '',
          completedDay: cd, completedMonth: cm, completedYear: cy,
          completedHour: ch, completedMinute: cmin,
        });
      });
    });
  }

  set<K extends keyof OfficialFormModel>(key: K, value: OfficialFormModel[K]): void {
    this.form.update(f => ({ ...f, [key]: value }));
    this.store.markDirty('G');
  }

  /** Fill "Completed by" date & time with the current moment. */
  stampCompletedNow(): void {
    const now = new Date();
    const pad = (n: number) => String(n).padStart(2, '0');
    this.form.update(f => ({
      ...f,
      completedDay: pad(now.getDate()),
      completedMonth: pad(now.getMonth() + 1),
      completedYear: String(now.getFullYear()),
      completedHour: pad(now.getHours()),
      completedMinute: pad(now.getMinutes()),
    }));
    this.store.markDirty('G');
  }

  /** Same as above for the office date stamp. */
  stampDateToday(): void {
    const now = new Date();
    const pad = (n: number) => String(n).padStart(2, '0');
    this.form.update(f => ({
      ...f,
      dateStampDay: pad(now.getDate()),
      dateStampMonth: pad(now.getMonth() + 1),
      dateStampYear: String(now.getFullYear()),
    }));
    this.store.markDirty('G');
  }

  async onFileSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    await this.uploadFile(file);
    input.value = '';
  }

  async uploadFile(file: File): Promise<void> {
    if (this.uploading()) return;
    this.uploading.set(true);
    try {
      await this.store.uploadAttachment(file, file.name, this.uploadCategory());
    } finally {
      this.uploading.set(false);
    }
  }

  /** Signatures are uploaded first (as attachments, like the accident sketch), then the official fields. */
  async saveOfficial(signatures: Partial<Record<SignatureCategory, Blob | null>>): Promise<void> {
    const issues = validateSectionG(this.form());
    this.store.setIssues('G', issues);
    if (issues.length) return; // nothing is uploaded or saved until the dates and time are valid
    this.savingOfficial.set(true);
    // Read the form before uploading: each signature upload reloads the report, which used to reset these
    // fields to the last saved (empty) values, so the save stored blanks.
    const f = this.form();
    try {
      for (const [category, blob] of Object.entries(signatures)) {
        if (blob) await this.store.uploadAttachment(blob, `${kebab(category)}.png`, category);
      }

      await this.store.saveSection('G', {
        occurredObNumber: f.occurredObNumber || null,
        occurredAccidentRegisterNo: f.occurredAccidentRegisterNo || null,
        occurredSapsCasNo: f.occurredSapsCasNo || null,
        occurredDepartmentName: f.occurredDepartmentName || null,
        dateStamp: joinDate(f.dateStampYear, f.dateStampMonth, f.dateStampDay),
        capturingNumber: f.capturingNumber || null,
        inspectedByInitials: f.inspectedByInitials || null,
        inspectedByRank: f.inspectedByRank || null,
        inspectedBySurname: f.inspectedBySurname || null,
        inspectedByServiceNumber: f.inspectedByServiceNumber || null,
        inspectedComments: f.inspectedComments || null,
        reportedDepartmentName: f.reportedDepartmentName || null,
        reportedObNumber: f.reportedObNumber || null,
        completedByRole: f.completedByRole || null,
        completedByInitials: f.completedByInitials || null,
        completedByRank: f.completedByRank || null,
        completedBySurname: f.completedBySurname || null,
        completedByServiceNumber: f.completedByServiceNumber || null,
        completedDate: joinDate(f.completedYear, f.completedMonth, f.completedDay),
        completedTime: f.completedHour && f.completedMinute
          ? `${f.completedHour.padStart(2, '0')}:${f.completedMinute.padStart(2, '0')}:00`
          : null,
      });
    } finally {
      this.savingOfficial.set(false);
    }
  }

  /** Opens a section from the submit checklist (asks first when Section G has unsaved changes). */
  goToSection(code: SectionCode): void {
    if (this.container) { void this.container.selectSection(code); return; }
    this.store.setActiveSection(code);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  async submitReport(): Promise<void> {
    const again = this.store.report()?.status === 'Returned';
    const ok = await this.dialog.confirm({
      title: again ? 'Submit the corrected report for review?' : 'Submit the official CR1 report?',
      text: 'It is checked against CR1 Rules 10 & 11 and sent to an admin of your area for review. ' +
        'You cannot change it while it is being reviewed; if something needs fixing it comes back to you.',
      confirmText: again ? 'Submit again' : 'Submit report',
      cancelText: 'Not yet',
    });
    if (!ok) return;
    await this.store.submitReport();
  }

  async confirmCancel(): Promise<void> {
    if (!this.canConfirmCancel()) return;
    const sure = await this.dialog.confirmDanger({
      title: 'Cancel this CR1 report?',
      text: `It will be marked CANCELLED (Rule 31) with the reason "${this.cancelReason().trim()}". This cannot be undone.`,
      confirmText: 'Yes, cancel report',
      cancelText: 'Keep report',
    });
    if (!sure) return;
    const ok = await this.store.cancelReport(this.cancelReason().trim());
    if (ok) {
      this.showCancelBox.set(false);
      this.cancelReason.set('');
    }
  }

  private empty(): OfficialFormModel {
    return {
      occurredObNumber: '', occurredAccidentRegisterNo: '', occurredSapsCasNo: '', occurredDepartmentName: '',
      dateStampDay: '', dateStampMonth: '', dateStampYear: '',
      inspectedByInitials: '', inspectedByRank: '', inspectedBySurname: '', inspectedByServiceNumber: '',
      capturingNumber: '', inspectedComments: '',
      reportedDepartmentName: '', reportedObNumber: '',
      completedByRole: '', completedByInitials: '', completedByRank: '', completedBySurname: '',
      completedByServiceNumber: '', completedDay: '', completedMonth: '', completedYear: '',
      completedHour: '', completedMinute: '',
    };
  }
}

const SAST_OFFSET_MS = 2 * 60 * 60 * 1000; // South Africa: UTC+2, no daylight saving

/** [year, month, day, hour, minute] of a timestamp in SAST; empty strings when there is none. */
function sastParts(iso: string | null | undefined): [string, string, string, string, string] {
  const ms = iso ? Date.parse(iso) : NaN;
  if (Number.isNaN(ms)) return ['', '', '', '', ''];
  const [date, time] = new Date(ms + SAST_OFFSET_MS).toISOString().split('T');
  const [y, m, d] = date.split('-');
  const [h, min] = time.split(':');
  return [y, m, d, h, min];
}

function kebab(s: string): string {
  return s.replace(/([a-z])([A-Z])/g, '$1-$2').toLowerCase();
}
