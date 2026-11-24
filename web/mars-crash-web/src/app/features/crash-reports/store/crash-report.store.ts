import { computed, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { signalStore, withComputed, withMethods, withState, patchState } from '@ngrx/signals';
import { firstValueFrom } from 'rxjs';
import { CrashReportStatus, SectionCode } from '../../../core/models/mars-crash.models';

export interface CrashReportDetail {
  id: string;
  marsId: string;
  paperBookBarcode?: string;
  reporterIdNumber: string;
  status: CrashReportStatus;
  provinceId: number;
  districtId?: string;
  occurredAtStationId?: string;
  reportedAtOfficeId?: string;
  expiresAtUtc?: string;
  createdAtUtc: string;
  updatedAtUtc?: string;
  sectionProgress: Array<{ section: SectionCode; isSaved: boolean; lastSavedAtUtc?: string }>;
  location?: any;
  environment?: any;
  officialReview?: any;
  vehicles: any[];
  persons: any[];
  contributoryFactors: any[];
  witnesses: any[];
  attachments: any[];
}

interface CrashReportState {
  report: CrashReportDetail | null;
  activeSection: SectionCode;
  loading: boolean;
  savingSection: SectionCode | null;
  dirtySections: SectionCode[];
  error: string | null;
  bannerMessage: string | null;
}

const initialState: CrashReportState = {
  report: null,
  activeSection: 'A',
  loading: false,
  savingSection: null,
  dirtySections: [],
  error: null,
  bannerMessage: null,
};

export const CrashReportStore = signalStore(
  withState(initialState),
  withComputed((store) => ({
    isLocked: computed(() => {
      const st = store.report()?.status;
      return st === 'Submitted' || st === 'Expired' || st === 'Cancelled';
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
  })),
  withMethods((store, http = inject(HttpClient)) => ({
    setActiveSection(section: SectionCode): void {
      patchState(store, { activeSection: section, bannerMessage: null, error: null });
    },

    markDirty(section: SectionCode): void {
      const current = store.dirtySections();
      if (!current.includes(section)) {
        patchState(store, { dirtySections: [...current, section] });
      }
    },

    clearDirty(section: SectionCode): void {
      patchState(store, { dirtySections: store.dirtySections().filter(s => s !== section) });
    },

    async load(id: string): Promise<void> {
      patchState(store, { loading: true, error: null });
      try {
        const data = await firstValueFrom(http.get<CrashReportDetail>(`/api/crash-reports/${id}`));
        patchState(store, { report: data, loading: false, dirtySections: [] });
      } catch {
        patchState(store, { loading: false, error: 'Failed to load CR1 report.' });
      }
    },

    async saveSection(section: SectionCode, payload: unknown): Promise<boolean> {
      const id = store.report()?.id;
      if (!id) return false;

      patchState(store, { savingSection: section, error: null, bannerMessage: null });
      try {
        await firstValueFrom(http.put(`/api/crash-reports/${id}/section-${section.toLowerCase()}`, payload));
        const refreshed = await firstValueFrom(http.get<CrashReportDetail>(`/api/crash-reports/${id}`));
        patchState(store, {
          report: refreshed,
          savingSection: null,
          dirtySections: store.dirtySections().filter(s => s !== section),
          bannerMessage: `Section ${section} saved successfully.`,
        });
        return true;
      } catch (err: any) {
        patchState(store, {
          savingSection: null,
          error: err?.error?.error ?? `Failed to save Section ${section}.`,
        });
        return false;
      }
    },

    async uploadAttachment(file: Blob, fileName: string, category: string): Promise<boolean> {
      const id = store.report()?.id;
      if (!id) return false;

      const formData = new FormData();
      formData.append('file', file, fileName);

      try {
        await firstValueFrom(
          http.post(`/api/crash-reports/${id}/attachments?category=${category}`, formData)
        );
        const refreshed = await firstValueFrom(http.get<CrashReportDetail>(`/api/crash-reports/${id}`));
        patchState(store, { report: refreshed });
        return true;
      } catch {
        patchState(store, { error: 'Attachment upload failed.' });
        return false;
      }
    },

    async downloadAttachment(attachmentId: string): Promise<void> {
      const id = store.report()?.id;
      if (!id) return;
      const blob = await firstValueFrom(
        http.get(`/api/crash-reports/${id}/attachments/${attachmentId}`, { responseType: 'blob' })
      );
      const url = URL.createObjectURL(blob);
      window.open(url, '_blank');
      setTimeout(() => URL.revokeObjectURL(url), 10000);
    },

    async submitReport(): Promise<boolean> {
      const id = store.report()?.id;
      if (!id) return false;

      patchState(store, { savingSection: 'G', error: null, bannerMessage: null });
      try {
        await firstValueFrom(http.post(`/api/crash-reports/${id}/submit`, {}));
        const refreshed = await firstValueFrom(http.get<CrashReportDetail>(`/api/crash-reports/${id}`));
        patchState(store, {
          report: refreshed,
          savingSection: null,
          dirtySections: [],
          bannerMessage: 'CR1 Report submitted and locked! Official PDF is ready.',
        });
        return true;
      } catch (err: any) {
        const missing = err?.error?.errors?.MissingSections?.join(', ');
        patchState(store, {
          savingSection: null,
          error: missing ? `Cannot submit yet — missing: ${missing}` : (err?.error?.error ?? 'Submit failed.'),
        });
        return false;
      }
    },

    async cancelReport(reason: string): Promise<boolean> {
      const id = store.report()?.id;
      if (!id || !reason.trim()) return false;

      patchState(store, { savingSection: 'G', error: null, bannerMessage: null });
      try {
        await firstValueFrom(http.post(`/api/crash-reports/${id}/cancel`, { reason }));
        const refreshed = await firstValueFrom(http.get<CrashReportDetail>(`/api/crash-reports/${id}`));
        patchState(store, {
          report: refreshed,
          savingSection: null,
          bannerMessage: 'Report marked CANCELLED (Rule 31). PDF now carries diagonal cancellation lines.',
        });
        return true;
      } catch (err: any) {
        patchState(store, { savingSection: null, error: err?.error?.error ?? 'Cancel failed.' });
        return false;
      }
    },

    async downloadPdf(certified = false): Promise<void> {
      const r = store.report();
      if (!r) return;
      const blob = await firstValueFrom(
        http.get(`/api/crash-reports/${r.id}/pdf?certified=${certified}`, { responseType: 'blob' })
      );
      const url = URL.createObjectURL(blob);
      window.open(url, '_blank');
      setTimeout(() => URL.revokeObjectURL(url), 10000);
    },
  }))
);