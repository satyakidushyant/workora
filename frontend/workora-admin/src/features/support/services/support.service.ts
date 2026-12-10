import { api, type SupportTarget as Target } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { SupportAccessLog } from '@workora/shared/components/support/support-log-columns';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { PageQuery, SupportCompany, SupportEmployee, SupportUser } from '../types';

const write = (t: Target) => ({ support: t, silent: true });

/** The server's message of a fix-it action; a refused rule (isSuccess false) is an error. */
const messageOf = ({ data }: { data: ApiResponse<boolean> }) => {
  if (!data.isSuccess) throw new ApiError(data.message ?? 'The action failed.', 400);
  return data.message ?? '';
};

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
  /** Any paged list of the organization, read-only (departments, designations, branches, leave requests, payroll runs). */
  list: async <T>(t: Target, path: string, q: PageQuery) =>
    unwrap(await api.get<ApiResponse<PagedResult<T>>>(path, { params: q, support: t })),
  /** Fix-it actions; they need a support view opened with Allow changes. Each returns the server's message. */
  unlock: async (t: Target, userId: number) => messageOf(await api.patch<ApiResponse<boolean>>(`/api/v1/users/${userId}/unlock`, undefined, write(t))),
  activate: async (t: Target, userId: number) => messageOf(await api.patch<ApiResponse<boolean>>(`/api/v1/users/${userId}/activate`, undefined, write(t))),
  deactivate: async (t: Target, userId: number) => messageOf(await api.patch<ApiResponse<boolean>>(`/api/v1/users/${userId}/deactivate`, undefined, write(t))),
  sendPasswordLink: async (t: Target, userId: number) =>
    messageOf(await api.post<ApiResponse<boolean>>(`/api/v1/users/${userId}/send-password-link`, undefined, write(t))),
  log: async (t: Target, pageNumber: number) =>
    unwrap(await api.get<ApiResponse<PagedResult<SupportAccessLog>>>('/api/v1/tenant/support-access-log', { params: { pageNumber, pageSize: 10 }, support: t })),
};
