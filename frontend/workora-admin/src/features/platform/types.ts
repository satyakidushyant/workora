import type { ModuleOverride, TenantProfile, TenantSubscription } from '@workora/shared/types/tenant';

export type { ModuleOverride, TenantProfile, TenantSubscription };

/** The platform dashboard (FR-02.10, FR-AC.11). */
export interface PlatformMetrics {
  totalOrganizations: number;
  activeOrganizations: number;
  suspendedOrganizations: number;
  totalSystemUsers: number;
  platformStaff: number;
  totalEmployees: number;
  activeSubscriptionPlans: number;
  organizationsByStatus: { status: string; count: number }[];
  payingOrganizations: number;
  trialOrganizations: number;
  monthlyRecurringRevenue: number;
  seatsSold: number;
  seatsUsed: number;
  plans: { planName: string; organizations: number; monthlyRecurringRevenue: number; seatsSold: number; seatsUsed: number }[];
  moduleUsage: { moduleCode: string; organizations: number }[];
  health: {
    emailsPending: number;
    emailsFailed: number;
    smsPending: number;
    smsFailed: number;
    oldestPendingEmailMinutes: number | null;
    isHealthy: boolean;
  };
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

/** How often a plan is billed; the API sends the number (SubscriptionBillingCycle). */
export const BillingCycle = { 1: 'month', 2: 'year' } as const;
export type BillingCycleCode = keyof typeof BillingCycle;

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
  billingCycle: BillingCycleCode;
  isActive: boolean;
  modules: string[];
}

/** What the API takes to create a plan or change it (FR-01.1). Core modules are always added by the API. */
export interface PlanInput {
  name: string;
  description: string;
  price: number;
  billingCycle: BillingCycleCode;
  maxEmployees: number;
  maxCompanies: number;
  trialDays: number;
  isPublic: boolean;
  modules: string[] | null;
}

/** What a SuperAdmin may change in an organization's profile (FR-02.4). */
export interface OrganizationProfileInput {
  name: string;
  legalName: string | null;
  primaryEmail: string;
  phone: string | null;
  countryCode: string;
  timeZone: string;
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
