import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AdminUser,
  AdminUserQuery,
  AnalyticsSummary,
  AssignUserOfficeRequest,
  AttachmentReviewed,
  AuditLogEntry,
  DraftExtended,
  ExtendDraftRequest,
  FatalUpdate,
  OfficeAssigned,
  Paged,
  PendingAttachment,
  ReviewAttachmentRequest,
  Rule29FatalUpdateRequest,
  StationTransfer,
  TransferAccepted,
} from '../models/admin.models';

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}admin`;
  private readonly reportsBase = `${environment.apiUrl}crash-reports`;

  pendingAttachments(): Promise<PendingAttachment[]> {
    return firstValueFrom(this.http.get<PendingAttachment[]>(`${this.base}/attachments/pending`));
  }

  reviewAttachment(attachmentId: string, body: ReviewAttachmentRequest): Promise<AttachmentReviewed> {
    return firstValueFrom(this.http.post<AttachmentReviewed>(`${this.base}/attachments/${attachmentId}/review`, body));
  }

  attachmentFile(reportId: string, attachmentId: string): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.reportsBase}/${reportId}/attachments/${attachmentId}`, { responseType: 'blob' }));
  }

  extendDraft(reportId: string, body: ExtendDraftRequest): Promise<DraftExtended> {
    return firstValueFrom(this.http.post<DraftExtended>(`${this.base}/crash-reports/${reportId}/extend-draft`, body));
  }

  markFatal(reportId: string, personId: string, body: Rule29FatalUpdateRequest): Promise<FatalUpdate> {
    return firstValueFrom(
      this.http.post<FatalUpdate>(`${this.base}/crash-reports/${reportId}/persons/${personId}/mark-fatal`, body),
    );
  }

  auditLogs(reportId: string): Promise<AuditLogEntry[]> {
    return firstValueFrom(this.http.get<AuditLogEntry[]>(`${this.base}/crash-reports/${reportId}/audit-logs`));
  }

  pendingTransfers(): Promise<StationTransfer[]> {
    return firstValueFrom(this.http.get<StationTransfer[]>(`${this.base}/transfers`));
  }

  acceptTransfer(transferId: string): Promise<TransferAccepted> {
    return firstValueFrom(this.http.post<TransferAccepted>(`${this.base}/transfers/${transferId}/accept`, {}));
  }

  analytics(): Promise<AnalyticsSummary> {
    return firstValueFrom(this.http.get<AnalyticsSummary>(`${this.base}/analytics/summary`));
  }

  users(query: AdminUserQuery): Promise<Paged<AdminUser>> {
    let params = new HttpParams()
      .set('page', query.page ?? 1)
      .set('pageSize', query.pageSize ?? 25);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.filter && query.filter !== 'all') params = params.set('filter', query.filter);
    return firstValueFrom(this.http.get<Paged<AdminUser>>(`${this.base}/users`, { params }));
  }

  assignOffice(userId: string, body: AssignUserOfficeRequest): Promise<OfficeAssigned> {
    return firstValueFrom(this.http.post<OfficeAssigned>(`${this.base}/users/${userId}/assign-office`, body));
  }
}

/** ProblemDetails "detail" first (new API), then the old { error } shape. */
export function problemMessage(err: unknown, fallback = 'Something went wrong.'): string {
  const body = (err as { error?: unknown })?.error as
    | { detail?: string; error?: string; title?: string; errors?: Record<string, string[]> }
    | undefined;
  if (body?.errors) return Object.values(body.errors).flat().join('\n');
  return body?.detail ?? body?.error ?? body?.title ?? fallback;
}
