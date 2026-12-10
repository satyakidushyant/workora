import { api, type SupportTarget as Target } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { SupportAccessLog } from '@workora/shared/components/support/support-log-columns';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { PageQuery, SupportCompany, SupportEmployee, SupportUser } from '../types';

/**
 * Read-only calls into one organization. Each request carries X-Tenant-Id and X-Support-Reason
 * (and X-Company-Id for company data); the API records every call in the organization's support log.
 */
export const supportService = {
  companies: async (t: Target) => unwrap(await api.get<ApiResponse<SupportCompany[]>>('/api/v1/companies', { support: t })),
  employees: async (t: Target, q: PageQuery) =>
    unwrap(await api.get<ApiResponse<PagedResult<SupportEmployee>>>('/api/v1/employees', { params: q, support: t })),
  users: async (t: Target, q: PageQuery) =>
    unwrap(await api.get<ApiResponse<PagedResult<SupportUser>>>('/api/v1/users', { params: q, support: t })),
  /** One-time code, valid for 60 seconds, that opens the organization in the portal (FR-AC.5). */
  handoff: async (tenantUuid: string, reason: string, allowChanges: boolean) =>
    unwrap(await api.post<ApiResponse<{ code: string; expiresAt: string }>>('/api/v1/support-sessions/handoff', { tenantUuid, reason, allowChanges }, { silent: true })),
  log: async (t: Target, pageNumber: number) =>
    unwrap(await api.get<ApiResponse<PagedResult<SupportAccessLog>>>('/api/v1/tenant/support-access-log', { params: { pageNumber, pageSize: 10 }, support: t })),
};
