export type MasterKind = 'departments' | 'designations' | 'branches';

export interface Department {
  /** The department's uuid; company-structure ids are uuids (FR-AC.17). */
  id: string;
  companyId: string;
  companyName: string | null;
  code: string;
  name: string;
  headEmployeeId: string | null;
  parentDepartmentId: string | null;
  parentDepartmentName: string | null;
  designationsCount: number;
  isActive: boolean;
  createdAt: string;
}

export interface Designation {
  id: string;
  departmentId: string;
  departmentName: string | null;
  title: string;
  level: number;
  grade: string | null;
  description: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface Branch {
  id: string;
  companyId: string;
  companyName: string | null;
  name: string;
  code: string;
  location: string;
  address: string | null;
  timezone: string;
  isHeadOffice: boolean;
  /** Two-letter Indian state code; decides professional tax. */
  state: string | null;
  /** Where the branch is, for the distance of web check-ins (FR-17.1). */
  latitude: number | null;
  longitude: number | null;
  /** Web check-ins further than this are refused; null for no limit. */
  geofenceRadiusMeters: number | null;
  isActive: boolean;
  createdAt: string;
}

export interface MasterQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  companyId?: string;
  departmentId?: string;
}

export interface CompanyRecord {
  /** The company's uuid. */
  id: string;
  /** Row version; sent back on save so a save over someone else's change is refused. */
  version: number;
  name: string;
  code: string;
  registrationNumber: string | null;
  taxId: string | null;
  email: string | null;
  phone: string | null;
  website: string | null;
  hasLogo: boolean;
  fiscalYearStartMonth: number;
  currency: string;
  address: string | null;
  tan: string | null;
  gstin: string | null;
  pfEstablishmentCode: string | null;
  esicEmployerCode: string | null;
  ptRegistrationNumber: string | null;
  /** Who signs the tax certificates (Form 16 / Form 130). */
  taxSignatoryName: string | null;
  taxSignatoryDesignation: string | null;
  stateCode: string | null;
  isActive: boolean;
}

export interface DepartmentInput { code: string; name: string; parentDepartmentId: string | null; headEmployeeId: string | null }
export interface DesignationInput { departmentId: string; title: string; level: number; grade?: string | null; description?: string | null }
export interface BranchInput {
  name: string; code: string; location: string; address?: string | null; timezone: string; isHeadOffice: boolean; state?: string | null;
  latitude?: number | null; longitude?: number | null; geofenceRadiusMeters?: number | null;
}
