/** Mirrors the backend /auth/me contract (UserProfileDto, MultiTenancy_Architecture.md §6.5). */
export type UserType = 'platform' | 'tenant';

export interface TenantSummary {
  uuid: string;
  code: string;
  name: string;
  status: TenantStatus;
}

export type TenantStatus = 'Provisioning' | 'Trial' | 'Active' | 'PastDue' | 'Expired' | 'Suspended' | 'Cancelled';

export interface CompanySummary {
  uuid: string;
  code: string;
  name: string;
  isDefault: boolean;
}

export interface SubscriptionSummary {
  planCode: string;
  planName: string;
  status: 'Trial' | 'Active' | 'PastDue' | 'Cancelled' | 'Expired';
  endDate: string | null;
  graceUntil: string | null;
  seatLimit: number;
  companyLimit: number;
  isReadOnly: boolean;
}

export interface Me {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  employeeId: number | null;
  employeeCode?: string | null;
  departmentName?: string | null;
  designationTitle?: string | null;
  roles: string[];
  permissions: string[];
  userType: UserType;
  tenant: TenantSummary | null;
  activeCompany: CompanySummary | null;
  companies: CompanySummary[];
  supportMode: boolean;
  supportWriteAllowed: boolean;
  modules: string[];
  subscription: SubscriptionSummary | null;
}
