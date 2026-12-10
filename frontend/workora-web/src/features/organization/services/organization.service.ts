import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { Company, SupportAccessLog, TenantProfile } from '../types';

export const organizationService = {
  profile: async () => unwrap(await api.get<ApiResponse<TenantProfile>>('/api/v1/tenant')),
  update: async (body: { name: string; primaryEmail: string; phone?: string | null; legalName?: string | null }) =>
    unwrap(await api.put<ApiResponse<TenantProfile>>('/api/v1/tenant', body, { silent: true })),
  supportLog: async (pageNumber: number) =>
    unwrap(await api.get<ApiResponse<PagedResult<SupportAccessLog>>>('/api/v1/tenant/support-access-log', { params: { pageNumber, pageSize: 10 } })),
  companies: async () => unwrap(await api.get<ApiResponse<Company[]>>('/api/v1/companies')),
  /** Deactivates (active false) or reactivates a company. */
  setCompanyActive: async (uuid: string, active: boolean) =>
    unwrap(await api.post<ApiResponse<Company>>(`/api/v1/companies/${uuid}/${active ? 'reactivate' : 'deactivate'}`, {}, { silent: true })),
  createCompany: async (body: { name: string; code: string; email?: string; currency: string; fiscalYearStartMonth: number }) =>
    unwrap(await api.post<ApiResponse<Company>>('/api/v1/companies', body, { silent: true })),
  /** Downloads the organization export (ZIP of CSV files). */
  exportData: async () => {
    const res = await api.get<Blob>('/api/v1/tenant/export', { responseType: 'blob', timeout: 120_000 });
    const url = URL.createObjectURL(res.data);
    const a = Object.assign(document.createElement('a'), { href: url, download: 'workora-export.zip' });
    a.click();
    URL.revokeObjectURL(url);
  },
};
