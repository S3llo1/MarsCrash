import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '@env/environment';
import {
  AdminOffice,
  AdminOfficeQuery,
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
  ReturnForReworkRequest,
  ReviewDecision,
  ReviewQueuePage,
  ReviewQueueQuery,
  ReviewStatus,
  ReviewSubmitter,
  SaveOfficeRequest,
  Rule29FatalUpdateRequest,
  StationTransfer,
  TransferAccepted,
} from '../models/admin.models';

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}admin`;
  private readonly reportsBase = `${environment.apiUrl}crash-reports`;

  // ── Report review ──
  reviewQueue(q: ReviewQueueQuery): Promise<ReviewQueuePage> {
    let params = new HttpParams()
      .set('status', q.status).set('submittedBy', q.submittedBy).set('page', q.page).set('pageSize', q.pageSize);
    if (q.officerId) params = params.set('officerId', q.officerId);
    if (q.search?.trim()) params = params.set('search', q.search.trim());
    return firstValueFrom(this.http.get<ReviewQueuePage>(`${this.base}/review/reports`, { params }));
  }

  reviewSubmitters(status: ReviewStatus): Promise<ReviewSubmitter[]> {
    return firstValueFrom(this.http.get<ReviewSubmitter[]>(`${this.base}/review/submitters`, { params: { status } }));
  }

  verifyReport(reportId: string): Promise<ReviewDecision> {
    return firstValueFrom(this.http.post<ReviewDecision>(`${this.base}/review/reports/${reportId}/verify`, {}));
  }

  returnReport(reportId: string, body: ReturnForReworkRequest): Promise<ReviewDecision> {
    return firstValueFrom(this.http.post<ReviewDecision>(`${this.base}/review/reports/${reportId}/return`, body));
  }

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

  // ── Stations: SAPS and metro police / traffic offices ──
  offices(query: AdminOfficeQuery): Promise<Paged<AdminOffice>> {
    let params = new HttpParams().set('page', query.page ?? 1).set('pageSize', query.pageSize ?? 25);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.provinceId) params = params.set('provinceId', query.provinceId);
    if (query.type) params = params.set('type', query.type);
    if (query.includeInactive) params = params.set('includeInactive', true);
    return firstValueFrom(this.http.get<Paged<AdminOffice>>(`${this.base}/offices`, { params }));
  }

  createOffice(body: SaveOfficeRequest): Promise<AdminOffice> {
    return firstValueFrom(this.http.post<AdminOffice>(`${this.base}/offices`, body));
  }

  updateOffice(id: string, body: SaveOfficeRequest): Promise<AdminOffice> {
    return firstValueFrom(this.http.put<AdminOffice>(`${this.base}/offices/${id}`, body));
  }

  setOfficeActive(id: string, isActive: boolean): Promise<AdminOffice> {
    return firstValueFrom(this.http.post<AdminOffice>(`${this.base}/offices/${id}/active`, { isActive }));
  }

  assignOffice(userId: string, body: AssignUserOfficeRequest): Promise<OfficeAssigned> {
    return firstValueFrom(this.http.post<OfficeAssigned>(`${this.base}/users/${userId}/assign-office`, body));
  }
}

