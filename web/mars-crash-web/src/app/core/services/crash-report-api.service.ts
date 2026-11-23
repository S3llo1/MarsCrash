import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { MainRecordRow, SectionCode } from '../models/mars-crash.models';
import { CrashReportDetail } from '../../features/crash-reports/store/crash-report.store';

export interface CreateCrashReportPayload {
  provinceId: number;
  districtId: string | null;
  occurredAtStationId: string | null;
  reportedAtOfficeId: string | null;
  paperBookBarcode: string | null;
}

@Injectable({ providedIn: 'root' })
export class CrashReportApiService {
  private readonly http = inject(HttpClient);

  getReports(status?: string): Promise<MainRecordRow[]> {
    const query = status && status !== 'ALL' ? `?status=${status}` : '';
    return firstValueFrom(this.http.get<MainRecordRow[]>(`/api/crash-reports${query}`));
  }

  getReportById(id: string): Promise<CrashReportDetail> {
    return firstValueFrom(this.http.get<CrashReportDetail>(`/api/crash-reports/${id}`));
  }

  createReport(payload: CreateCrashReportPayload): Promise<{ id: string; marsId: string }> {
    return firstValueFrom(this.http.post<{ id: string; marsId: string }>('/api/crash-reports', payload));
  }

  saveSection(id: string, section: SectionCode, payload: unknown): Promise<unknown> {
    return firstValueFrom(this.http.put(`/api/crash-reports/${id}/section-${section.toLowerCase()}`, payload));
  }

  submitReport(id: string): Promise<unknown> {
    return firstValueFrom(this.http.post(`/api/crash-reports/${id}/submit`, {}));
  }

  cancelReport(id: string, reason: string): Promise<unknown> {
    return firstValueFrom(this.http.post(`/api/crash-reports/${id}/cancel`, { reason }));
    return firstValueFrom(this.http.post(`/api/crash-reports/${id}/cancel`, { reason }));
  }

  uploadAttachment(id: string, file: Blob, fileName: string, category: string): Promise<unknown> {
    const formData = new FormData();
    formData.append('file', file, fileName);
    return firstValueFrom(this.http.post(`/api/crash-reports/${id}/attachments?category=${category}`, formData));
  }

  downloadAttachmentBlob(id: string, attachmentId: string): Promise<Blob> {
    return firstValueFrom(
      this.http.get(`/api/crash-reports/${id}/attachments/${attachmentId}`, { responseType: 'blob' })
    );
  }

  downloadPdfBlob(id: string, certified = false): Promise<Blob> {
    return firstValueFrom(
      this.http.get(`/api/crash-reports/${id}/pdf?certified=${certified}`, { responseType: 'blob' })
    );
  }
}