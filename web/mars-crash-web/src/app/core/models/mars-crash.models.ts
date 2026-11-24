export type CrashReportStatus = 'New' | 'Incomplete' | 'Submitted' | 'Expired' | 'Cancelled';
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