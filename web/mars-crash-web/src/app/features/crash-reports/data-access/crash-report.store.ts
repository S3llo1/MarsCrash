import { computed, inject } from '@angular/core';
import { signalStore, withComputed, withMethods, withState, patchState } from '@ngrx/signals';
import { CrashReportDetail, SectionCode } from '@core/models/mars-crash.models';
import { CrashReportApiService } from '@core/api/crash-report-api.service';
import { problemMessage } from '@core/api/problem-message';
import { ToastService } from '@core/ui/toast.service';
import { FormIssue, issuesFromProblem } from '@core/validation/cr1-validators';


interface CrashReportState {
  report: CrashReportDetail | null;
  activeSection: SectionCode;
  loading: boolean;
  savingSection: SectionCode | null;
  dirtySections: SectionCode[];
  error: string | null;
  bannerMessage: string | null;
  /** Problems to fix per section: found before Save, or returned by the API (400 field errors). */
  issues: Partial<Record<SectionCode, FormIssue[]>>;
}

const initialState: CrashReportState = {
  report: null,
  activeSection: 'A',
  loading: false,
  savingSection: null,
  dirtySections: [],
  error: null,
  bannerMessage: null,
  issues: {},
};

function openBlob(blob: Blob): void {
  const url = URL.createObjectURL(blob);
  window.open(url, '_blank');
  setTimeout(() => URL.revokeObjectURL(url), 10000);
}

export const CrashReportStore = signalStore(
  withState(initialState),
  withComputed((store) => ({
    isLocked: computed(() => {
      const st = store.report()?.status;
      // Returned reports are open again so the submitter can fix what the reviewer listed.
      return st === 'Submitted' || st === 'Verified' || st === 'Expired' || st === 'Cancelled';
    }),
    savedVehicles: computed(() => store.report()?.vehicles ?? []),
    casualtySummary: computed(() => {
      const persons = store.report()?.persons ?? [];
      return {
        fatal: persons.filter(p => p.injurySeverityCode === '1').length,
        serious: persons.filter(p => p.injurySeverityCode === '2').length,
        slight: persons.filter(p => p.injurySeverityCode === '3').length,
        uninjured: persons.filter(p => !p.injurySeverityCode || p.injurySeverityCode === '4').length,
      };
    }),
    savedSectionSet: computed(() => {
      const prog = store.report()?.sectionProgress ?? [];
      return new Set(prog.filter(p => p.isSaved).map(p => p.section));
    }),
    /** When each section was last saved (for "Saved 14:32" in the section list). */
    lastSavedAt: computed(() => {
      const map = new Map<SectionCode, string>();
      for (const p of store.report()?.sectionProgress ?? []) if (p.isSaved && p.lastSavedAtUtc) map.set(p.section, p.lastSavedAtUtc);
      return map;
    }),
    /** While returned: the reviewer's notes for this round (overall first, then by section). */
    reworkNotes: computed(() => {
      const r = store.report();
      if (r?.status !== 'Returned') return [];
      return (r.reviewNotes ?? [])
        .filter(n => n.round === r.reviewRound)
        .sort((a, b) => (a.section ?? '').localeCompare(b.section ?? ''));
    }),
    /** Sections the reviewer flagged in this round. */
    reworkSections: computed(() => {
      const r = store.report();
      if (r?.status !== 'Returned') return new Set<SectionCode>();
      return new Set((r.reviewNotes ?? []).filter(n => n.round === r.reviewRound && n.section).map(n => n.section!));
    }),
    /** What still stops submission, worked out by the server with the same rules as Submit. */
    submitBlockers: computed(() => store.report()?.submitBlockers ?? []),
  })),
  withMethods((store, api = inject(CrashReportApiService), toast = inject(ToastService)) => {
    const refresh = async (id: string): Promise<void> => {
      patchState(store, { report: await api.getReportById(id) });
    };

    return {
      setActiveSection(section: SectionCode): void {
        patchState(store, { activeSection: section, bannerMessage: null, error: null });
      },

      markDirty(section: SectionCode): void {
        const current = store.dirtySections();
        if (!current.includes(section)) {
          patchState(store, { dirtySections: [...current, section] });
        }
      },

      /** Shows the problems for a section (an empty list clears them). */
      setIssues(section: SectionCode, list: FormIssue[]): void {
        patchState(store, { issues: { ...store.issues(), [section]: list } });
      },

      issuesFor(section: SectionCode): FormIssue[] {
        return store.issues()[section] ?? [];
      },

      clearDirty(section: SectionCode): void {
        patchState(store, { dirtySections: store.dirtySections().filter(s => s !== section) });
      },

      async load(id: string): Promise<void> {
        patchState(store, { loading: true, error: null });
        try {
          const data = await api.getReportById(id);
          patchState(store, { report: data, loading: false, dirtySections: [] });
        } catch (err) {
          patchState(store, { loading: false, error: problemMessage(err, 'Failed to load CR1 report.') });
        }
      },

      /** Used by the officer panel after extend-draft / Rule 29 updates. */
      async reload(): Promise<void> {
        const id = store.report()?.id;
        if (!id) return;
        try {
          await refresh(id);
        } catch (err) {
          patchState(store, { error: problemMessage(err, 'Failed to refresh CR1 report.') });
        }
      },

      async saveSection(section: SectionCode, payload: unknown): Promise<boolean> {
        const id = store.report()?.id;
        if (!id) return false;

        patchState(store, { savingSection: section, error: null, bannerMessage: null });
        try {
          await api.saveSection(id, section, payload);
          // Saved: the section is clean before the reload, so its form shows exactly what the server stored.
          patchState(store, {
            dirtySections: store.dirtySections().filter(s => s !== section),
            issues: { ...store.issues(), [section]: [] },
          });
          await refresh(id);
          patchState(store, { savingSection: null });
          // Routine confirmation: a toast, not a dialog to dismiss seven times per report.
          toast.success(`Section ${section} saved`);
          return true;
        } catch (err) {
          // Field errors from the API go in the section's list, next to the Save button; anything else is a dialog.
          const fieldIssues = issuesFromProblem(err);
          if (fieldIssues.length > 0) {
            patchState(store, { savingSection: null, issues: { ...store.issues(), [section]: fieldIssues } });
            toast.error(`Section ${section} was not saved: fix the ${fieldIssues.length === 1 ? 'problem' : fieldIssues.length + ' problems'} listed above Save.`);
          } else {
            patchState(store, { savingSection: null, error: problemMessage(err, `Failed to save Section ${section}.`) });
          }
          return false;
        }
      },

      async uploadAttachment(file: Blob, fileName: string, category: string): Promise<boolean> {
        const id = store.report()?.id;
        if (!id) return false;

        try {
          await api.uploadAttachment(id, file, fileName, category);
          await refresh(id);
          return true;
        } catch (err) {
          patchState(store, { error: problemMessage(err, 'Attachment upload failed.') });
          return false;
        }
      },

      async downloadAttachment(attachmentId: string): Promise<void> {
        const id = store.report()?.id;
        if (!id) return;
        try {
          openBlob(await api.downloadAttachmentBlob(id, attachmentId));
        } catch (err) {
          patchState(store, { error: problemMessage(err, 'Could not open attachment.') });
        }
      },

      async submitReport(): Promise<boolean> {
        const id = store.report()?.id;
        if (!id) return false;

        patchState(store, { savingSection: 'G', error: null, bannerMessage: null });
        try {
          await api.submitReport(id);
          await refresh(id);
          patchState(store, {
            savingSection: null,
            dirtySections: [],
            bannerMessage: 'CR1 report submitted. An admin of your area will review it; you will see here if anything needs fixing.',
          });
          return true;
        } catch (err: any) {
          const missing: string[] | undefined = err?.error?.errors?.MissingSections;
          patchState(store, {
            savingSection: null,
            error: missing?.length ? `Cannot submit yet — missing: ${missing.join(', ')}` : problemMessage(err, 'Submit failed.'),
          });
          return false;
        }
      },

      async cancelReport(reason: string): Promise<boolean> {
        const id = store.report()?.id;
        if (!id || !reason.trim()) return false;

        patchState(store, { savingSection: 'G', error: null, bannerMessage: null });
        try {
          await api.cancelReport(id, reason);
          await refresh(id);
          patchState(store, {
            savingSection: null,
            bannerMessage: 'Report marked CANCELLED (Rule 31). PDF now carries diagonal cancellation lines.',
          });
          return true;
        } catch (err) {
          patchState(store, { savingSection: null, error: problemMessage(err, 'Cancel failed.') });
          return false;
        }
      },

      async downloadPdf(certified = false): Promise<void> {
        const r = store.report();
        if (!r) return;
        try {
          openBlob(await api.downloadPdfBlob(r.id, certified));
        } catch (err) {
          patchState(store, { error: problemMessage(err, 'Could not generate the PDF.') });
        }
      },
    };
  }),
);