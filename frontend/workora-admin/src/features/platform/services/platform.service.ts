import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { CompanySettings, CompanySettingValue } from '@workora/shared/types/settings';
import type { ChangeSubscriptionInput, CreateOrganizationInput, ModuleOverride, Organization, Plan, PlatformMetrics, TenantProfile } from '../types';

const base = '/api/v1/superadmin';

export interface OrganizationQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  isActive?: boolean;
}

export const platformService = {
  metrics: async () => unwrap(await api.get<ApiResponse<PlatformMetrics>>(`${base}/metrics`)),
  plans: async () => unwrap(await api.get<ApiResponse<Plan[]>>(`${base}/plans`)),
  /** The platform defaults of the company settings. */
  settings: async () => unwrap(await api.get<ApiResponse<CompanySettings>>(`${base}/settings`)),
  /** Changes platform defaults; a null value goes back to the built-in one. */
  saveSettings: async (values: CompanySettingValue[]) =>
    unwrap(await api.put<ApiResponse<CompanySettings>>(`${base}/settings`, { values }, { silent: true })),
  organizations: async (q: OrganizationQuery) =>
    unwrap(await api.get<ApiResponse<PagedResult<Organization>>>(`${base}/organizations`, { params: q })),
  organization: async (uuid: string) => unwrap(await api.get<ApiResponse<TenantProfile>>(`${base}/organizations/${uuid}`)),
  createOrganization: async (input: CreateOrganizationInput) =>
    unwrap(await api.post<ApiResponse<Organization>>(`${base}/organizations`, input, { silent: true })),
  changeSubscription: async (uuid: string, input: ChangeSubscriptionInput) =>
    unwrap(await api.put<ApiResponse<TenantProfile>>(`${base}/organizations/${uuid}/subscription`, { tenantUuid: uuid, ...input }, { silent: true })),
  setModules: async (uuid: string, overrides: ModuleOverride[]) =>
    unwrap(await api.put<ApiResponse<TenantProfile>>(`${base}/organizations/${uuid}/modules`, overrides)),
  changeStatus: async (uuid: string, action: 'suspend' | 'reactivate' | 'cancel', reason?: string) =>
    unwrap(await api.patch<ApiResponse<TenantProfile>>(`${base}/organizations/${uuid}/${action}`, { reason: reason ?? null })),
};
