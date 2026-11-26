// Mirrors MarsCrash.Application.Contracts.AdminContracts (camelCase JSON).

export type ScopeLevel = 'National' | 'Provincial' | 'District' | 'Station';
export type AssignableRole = 'Citizen' | 'Officer' | 'DistrictAdmin' | 'NationalAdmin';
export type UserFilter = 'all' | 'needs-office' | 'officers' | 'admins' | 'locked';

export const ROLE_LABELS: Record<AssignableRole, string> = {
  Citizen: 'Citizen',
  Officer: 'Officer',
  DistrictAdmin: 'District admin',
  NationalAdmin: 'National admin',
};

// ───────────── Requests ─────────────
export interface ReviewAttachmentRequest {
  approve: boolean;
  rejectionReason?: string | null;
}

export interface ExtendDraftRequest {
  extraHours: number;
}

export interface Rule29FatalUpdateRequest {
  reason: string;
}

export interface AssignUserOfficeRequest {
  role: AssignableRole;
  scopeLevel: ScopeLevel;
  provinceId?: number | null;
  districtId?: string | null;
  authorityOfficeId?: string | null;
}

export interface AdminUserQuery {
  search?: string;
  filter?: UserFilter;
  page?: number;
  pageSize?: number;
}

// ───────────── Responses ─────────────
export interface PendingAttachment {
  id: string;
  crashReportId: string;
  marsId: string;
  reportStatus: string;
  category: string;
  originalFileName: string;
  contentType: string;
  fileSizeBytes: number;
  createdAtUtc: string;
}

export interface AttachmentReviewed {
  id: string;
  reviewStatus: string;
  rejectionReason: string | null;
}

export interface DraftExtended {
  id: string;
  marsId: string;
  status: string;
  expiresAtUtc: string | null;
}

export interface FatalUpdate {
  id: string;
  surname: string | null;
  injurySeverityCode: string | null;
}

/** Still the raw StationTransfer entity on the API; only the fields the UI uses. */
export interface StationTransfer {
  id: string;
  crashReportId: string;
  fromOfficeId: string;
  toStationId: string;
  createdAtUtc?: string;
}

export interface TransferAccepted {
  id: string;
  status: string;
}

/** Still the raw AuditLog entity on the API; field names may differ, so all optional. */
export interface AuditLogEntry {
  id: string;
  action?: string;
  userId?: string | null;
  createdAtUtc?: string;
  detailsJson?: string | null;
  ipAddress?: string | null;
}

export interface AnalyticsSummary {
  totalReports: number;
  byStatus: Record<string, number>;
  chocorEscalations: number;
  totalFatalities: number;
}

export interface AdminUser {
  id: string;
  idNumber: string | null;
  email: string | null;
  firstName: string | null;
  lastName: string | null;
  isActivated: boolean;
  isLockedOut: boolean;
  role: AssignableRole | null;
  scopeLevel: ScopeLevel | null;
  provinceId: number | null;
  districtId: string | null;
  authorityOfficeId: string | null;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
}

export interface OfficeAssigned {
  userId: string;
  role: string;
  scopeLevel: string;
}

/** SAPS station or metro police / traffic office (admin › Stations). */
export type OfficeType = 'Saps' | 'Mmt';

export interface AdminOffice {
  id: string;
  stationCode: string;
  name: string;
  officeType: OfficeType;
  isActive: boolean;
  districtId: string;
  districtName: string;
  provinceId: number;
  latitude: number | null;
  longitude: number | null;
}

export interface AdminOfficeQuery {
  search?: string;
  provinceId?: number | null;
  type?: OfficeType | null;
  includeInactive?: boolean;
  page?: number;
  pageSize?: number;
}

export interface SaveOfficeRequest {
  name: string;
  officeType: OfficeType;
  districtId: string;
  latitude: number | null;
  longitude: number | null;
}

// ───────────── Report review (every submission is reviewed by an admin of the area) ─────────────

export type ReviewStatus = 'Submitted' | 'Returned' | 'Verified';
export type SubmitterKind = 'All' | 'Citizen' | 'Officer';

export interface ReviewQueueQuery {
  status: ReviewStatus;
  submittedBy: SubmitterKind;
  officerId?: string | null;
  search?: string;
  page: number;
  pageSize: number;
}

export interface ReviewCaptureSummary {
  sectionsSaved: number;
  vehicles: number;
  drivers: number;
  passengers: number;
  pedestrians: number;
  fatal: number;
  serious: number;
  slight: number;
  factors: number;
  witnesses: number;
  attachments: number;
  attachmentsPending: number;
  attachmentsRejected: number;
  hasSketch: boolean;
  hasLocation: boolean;
}

export interface ReviewQueueItem {
  id: string;
  marsId: string;
  paperBookBarcode?: string | null;
  status: string;
  reviewRound: number;
  submittedAtUtc?: string | null;
  submittedByUserId?: string | null;
  submittedByName?: string | null;
  submittedByCitizen: boolean;
  stationName?: string | null;
  districtName?: string | null;
  expiresAtUtc?: string | null;
  isReworkOverdue: boolean;
  summary: ReviewCaptureSummary;
}

export interface ReviewQueueCounts {
  awaitingReview: number;
  returned: number;
  reworkOverdue: number;
  verified: number;
}

export interface ReviewQueuePage extends Paged<ReviewQueueItem> {
  counts: ReviewQueueCounts;
}

export interface ReviewSubmitter {
  userId: string;
  name: string;
  reports: number;
}

export interface ReviewNoteRequest {
  section: string | null;
  note: string;
}

export interface ReturnForReworkRequest {
  reason: string;
  notes: ReviewNoteRequest[];
}

export interface ReviewDecision {
  id: string;
  marsId: string;
  status: string;
  expiresAtUtc?: string | null;
}
