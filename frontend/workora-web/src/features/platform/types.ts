export interface PlatformMetrics {
  totalOrganizations: number;
  activeOrganizations: number;
  suspendedOrganizations: number;
  totalSystemUsers: number;
  totalEmployees: number;
  activeSubscriptionPlans: number;
}

export interface Organization {
  id: number;
  tenantUuid: string;
  name: string;
  code: string;
  email: string | null;
  phone: string | null;
  currency: string;
  isActive: boolean;
  createdAt: string;
  status: string | null;
  ownerEmail: string | null;
  employeeCount: number;
  branchCount: number;
  subscriptionPlan: string;
}

export interface Plan {
  id: number;
  code: string;
  name: string;
  description: string | null;
  price: number;
  maxEmployees: number | null;
  maxCompanies: number | null;
  trialDays: number;
  isPublic: boolean;
  billingCycle: string;
  isActive: boolean;
  modules: string[];
}

export interface ModuleOverride {
  moduleCode: string;
  isEnabled: boolean;
}

export interface TenantSubscription {
  planId: number | null;
  planCode: string | null;
  planName: string | null;
  status: string | null;
  startDate: string | null;
  endDate: string | null;
  graceUntil: string | null;
  seatLimit: number | null;
  seatsUsed: number;
  companyLimit: number | null;
  companiesUsed: number;
  isReadOnly: boolean;
  modules: string[];
  overrides: ModuleOverride[];
}

export interface TenantProfile {
  uuid: string;
  code: string;
  name: string;
  legalName: string | null;
  primaryEmail: string;
  phone: string | null;
  countryCode: string;
  timeZone: string;
  status: string;
  suspendedReason: string | null;
  subscription: TenantSubscription;
}

export interface CreateOrganizationInput {
  name: string;
  code: string;
  email?: string;
  phone?: string;
  currency: string;
  fiscalYearStartMonth: number;
  planId?: number;
  ownerEmail: string;
  ownerFirstName: string;
  ownerLastName: string;
}

export interface ChangeSubscriptionInput {
  planId: number;
  status: 'Active' | 'Trial';
  endDate: string | null;
  seatLimit: number | null;
  companyLimit: number | null;
}
