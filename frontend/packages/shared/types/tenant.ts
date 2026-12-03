/** Organization profile and subscription, as returned by /api/v1/tenant and the admin organization endpoints. */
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
