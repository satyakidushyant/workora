import type { ModuleOverride, TenantProfile, TenantSubscription } from '@workora/shared/types/tenant';

export type { ModuleOverride, TenantProfile, TenantSubscription };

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
