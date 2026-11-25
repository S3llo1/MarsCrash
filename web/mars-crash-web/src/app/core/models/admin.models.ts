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
