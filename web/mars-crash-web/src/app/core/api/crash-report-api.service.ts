import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
console.log('API =', environment.apiUrl);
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
  private readonly base = `${environment.apiUrl}crash-reports`;

  getReports(status?: string): Promise<MainRecordRow[]> {
    const params = status && status !== 'ALL' ? new HttpParams().set('status', status) : undefined;
    return firstValueFrom(this.http.get<MainRecordRow[]>(this.base, { params }));
  }

  getReportById(id: string): Promise<CrashReportDetail> {
    return firstValueFrom(this.http.get<CrashReportDetail>(`${this.base}/${id}`));
  }

  createReport(payload: CreateCrashReportPayload): Promise<{ id: string; marsId: string }> {
    return firstValueFrom(this.http.post<{ id: string; marsId: string }>(this.base, payload));
  }

  saveSection(id: string, section: SectionCode, payload: unknown): Promise<unknown> {
    return firstValueFrom(this.http.put(`${this.base}/${id}/section-${section.toLowerCase()}`, payload));
  }

  submitReport(id: string): Promise<unknown> {
    return firstValueFrom(this.http.post(`${this.base}/${id}/submit`, {}));
  }

  cancelReport(id: string, reason: string): Promise<unknown> {
    return firstValueFrom(this.http.post(`${this.base}/${id}/cancel`, { reason }));
  }

  uploadAttachment(id: string, file: Blob, fileName: string, category: string): Promise<unknown> {
    const formData = new FormData();
    formData.append('file', file, fileName);
    const params = new HttpParams().set('category', category);
    return firstValueFrom(this.http.post(`${this.base}/${id}/attachments`, formData, { params }));
  }

  downloadAttachmentBlob(id: string, attachmentId: string): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.base}/${id}/attachments/${attachmentId}`, { responseType: 'blob' }));
  }

  downloadPdfBlob(id: string, certified = false): Promise<Blob> {
    const params = new HttpParams().set('certified', certified);
    return firstValueFrom(this.http.get(`${this.base}/${id}/pdf`, { params, responseType: 'blob' }));
  }
}