import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '@env/environment';
import { CrashReportDetail, MainRecordRow, ReportPage, SectionCode } from '@core/models/mars-crash.models';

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
    // The list is paged now; admin views take the newest 100 (API maximum) until they get their own pager.
    let params = new HttpParams().set('page', 1).set('pageSize', 100);
    if (status && status !== 'ALL') params = params.set('status', status);
    return firstValueFrom(this.http.get<ReportPage>(this.base, { params })).then(p => p.items);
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