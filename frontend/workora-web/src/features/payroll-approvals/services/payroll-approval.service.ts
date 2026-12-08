import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { ApprovalLevelInput, ApprovalSetup, RunApprovals } from '../types';

const base = '/api/v1/payroll';
const silent = { silent: true };

/** The active company's payroll approval chain and where runs stand in it. */
export const payrollApprovalService = {
  setup: async () => unwrap(await api.get<ApiResponse<ApprovalSetup>>(`${base}/approval-levels`)),
  save: async (levels: ApprovalLevelInput[]) => unwrap(await api.put<ApiResponse<ApprovalSetup>>(`${base}/approval-levels`, { levels }, silent)),
  run: async (id: number) => unwrap(await api.get<ApiResponse<RunApprovals>>(`${base}/runs/${id}/approvals`)),
  sendBack: async (id: number, reason: string) => unwrap(await api.post<ApiResponse<RunApprovals>>(`${base}/runs/${id}/send-back`, { reason }, silent)),
};
