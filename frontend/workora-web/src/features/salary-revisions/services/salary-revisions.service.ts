import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { ProposeSalaryRevisionInput, SalaryRevision, SalaryRevisionList, SalaryRevisionOptions } from '../types';

const base = '/api/v1/salary-revisions';

/** Salary revisions of the active company. */
export const salaryRevisionsService = {
  list: async (status: number | null) =>
    unwrap(await api.get<ApiResponse<SalaryRevisionList>>(base, { params: status ? { status } : undefined })),
  options: async () => unwrap(await api.get<ApiResponse<SalaryRevisionOptions>>(`${base}/options`)),
  propose: async (input: ProposeSalaryRevisionInput) => unwrap(await api.post<ApiResponse<SalaryRevision>>(base, input)),
  forward: async (id: number, note?: string) => unwrap(await api.post<ApiResponse<SalaryRevision>>(`${base}/${id}/forward`, { note })),
  approve: async (id: number, note?: string) => unwrap(await api.post<ApiResponse<SalaryRevision>>(`${base}/${id}/approve`, { note })),
  reject: async (id: number, reason: string) => unwrap(await api.post<ApiResponse<SalaryRevision>>(`${base}/${id}/reject`, { reason })),
  cancel: async (id: number) => unwrap(await api.post<ApiResponse<SalaryRevision>>(`${base}/${id}/cancel`, {})),
};
