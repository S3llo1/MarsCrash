export type CrashReportStatus = 'New' | 'Incomplete' | 'Submitted' | 'Returned' | 'Verified' | 'Expired' | 'Cancelled';
export type SectionCode = 'A' | 'B' | 'C' | 'D' | 'E' | 'F' | 'G';

export interface AuthUser {
  id: string;
  idNumber: string;
  email: string;
  firstName: string;
  lastName: string;
  initials: string;
  roles: string[];
}

/** Step 1 of sign-in succeeded: a one-time PIN was sent; no tokens yet. */
export interface LoginChallenge {
  status: 'OtpRequired';
  challengeId: string;
  channel: 'Email' | 'Sms';
  destination: string;      // masked, e.g. "s•••o@gmail.com"
  expiresAtUtc: string;
  resendAfterSeconds: number;
  canUseSms: boolean;
}

export interface AuthTokenResponse {
  accessToken: string;
  expiresAtUtc: string;
  refreshToken: string;
  user: AuthUser;
}

export interface ProvinceDto {
  id: number;
  code: string;
  name: string;
}

export interface DistrictDto {
  id: string;
  code: string;
  name: string;
}

export interface AuthorityOfficeDto {
  id: string;
  stationCode: string;
  name: string;
  officeType: string;
  distanceKm?: number;
  provinceId?: number;
  districtId?: string;
}

/** An office suggested for a crash point (GET /api/jurisdictions/at). */
export interface OfficeMatch {
  id: string;
  stationCode: string;
  name: string;
  officeType: string;
  districtId: string;
  districtName?: string;
  provinceId?: number;
  distanceKm?: number;
}

/** CR1 Rule 6 match: the station whose precinct the point is in (or the nearest), plus the metro / traffic office. */
export interface JurisdictionMatch {
  station: OfficeMatch | null;
  method: 'Precinct' | 'Nearest' | 'TooFar' | 'OutsideSouthAfrica' | 'None';
  metro: OfficeMatch | null;
  nearby: AuthorityOfficeDto[];
}

export interface LookupResponse {
  provinces: ProvinceDto[];
  categories: Record<string, Array<{ code: string; label: string }>>;
}

export interface MainRecordRow {
  rowNumber: number;
  id: string;
  reporterIdNumber: string;
  createdAtUtc: string;
  marsId: string;
  paperBookBarcode?: string;
  status: CrashReportStatus;
  updatedAtUtc: string;
  expiresAtUtc?: string;
  savedSections: number;
  totalSections: number;
}

/** Counts per status across everything the user may see (not just the current page). */
export interface ReportCounts {
  all: number;
  new: number;
  incomplete: number;
  submitted: number;
  expired: number;
  cancelled: number;
  expiringWithin24h: number;
  returned: number;
  verified: number;
}

/** GET /api/crash-reports?page=&pageSize=&status=&search= */
export interface ReportPage {
  items: MainRecordRow[];
  page: number;
  pageSize: number;
  total: number;
  counts: ReportCounts;
}

/** SignalR ReportChanged event from /hubs/reports. */
export interface ReportChangedEvent {
  id: string;
  marsId: string;
  status: CrashReportStatus;
  change: 'Created' | 'SectionSaved' | 'Submitted' | 'Cancelled' | 'DraftExtended' | 'FatalUpdated' | 'AttachmentUploaded' | 'Verified' | 'Returned';
  atUtc: string;
  /** Who made the change: lets an editor ignore its own saves. */
  byUserId?: string | null;
}

/** Something that still stops submission (CR1 Rules 10 and 11), from the server. */
export interface SubmitBlocker {
  section: SectionCode;
  label: string;
  hint: string;
}

/** A crash report as returned by GET /api/crash-reports/{id} (all sections A–G). */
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
  submittedAtUtc?: string;
  cancelledAtUtc?: string;
  cancelledReason?: string;
  requiresOfficerVerification?: boolean;
  requiresChocorEscalation?: boolean;
  sectionProgress: Array<{ section: SectionCode; isSaved: boolean; lastSavedAtUtc?: string }>;
  /** Empty when the report can be submitted. */
  submitBlockers?: SubmitBlocker[];
  location?: any;
  environment?: any;
  officialReview?: any;
  vehicles: any[];
  persons: any[];
  contributoryFactors: any[];
  witnesses: any[];
  attachments: ReportAttachment[];

  // Review
  submittedByCitizen?: boolean;
  reviewRound?: number;
  returnedAtUtc?: string | null;
  returnReason?: string | null;
  verifiedAtUtc?: string | null;
  isReworkOverdue?: boolean;
  reviewNotes?: ReviewNote[];
}

export interface ReportAttachment {
  id: string;
  category: string;
  originalFileName: string;
  contentType: string;
  fileSizeBytes: number;
  reviewStatus: 'PendingReview' | 'Verified' | 'Rejected';
  rejectionReason?: string | null;
  createdAtUtc: string;
}

/** What a reviewer asked to fix (all rounds). section null = about the whole report. */
export interface ReviewNote {
  round: number;
  section: SectionCode | null;
  note: string;
  createdAtUtc: string;
}
