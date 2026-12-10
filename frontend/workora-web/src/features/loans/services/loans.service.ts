import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { Loan, LoanApplication, LoanQuery, LoanSettlement } from '../types';

const base = '/api/v1/loans';
const silent = { silent: true };

/** Loans and salary advances of the active company. */
export const loansService = {
  list: async (q: LoanQuery) => unwrap(await api.get<ApiResponse<PagedResult<Loan>>>(base, { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<Loan>>(`${base}/${id}`)),
  approve: async (id: number, disbursementDate: string) =>
    unwrap(await api.post<ApiResponse<Loan>>(`${base}/${id}/approve`, { disbursementDate }, silent)),
  /** HR sends a checked request to finance. */
  forward: async (id: number, note: string) =>
    unwrap(await api.post<ApiResponse<Loan>>(`${base}/${id}/forward`, { note: note || null }, silent)),
  reject: async (id: number, reason: string) =>
    unwrap(await api.post<ApiResponse<Loan>>(`${base}/${id}/reject`, { reason }, silent)),
  /** Closes an active loan early, paid off or written off; payroll stops deducting it. */
  settle: async (id: number, input: LoanSettlement) =>
    unwrap(await api.post<ApiResponse<Loan>>(`${base}/${id}/settle`, input, silent)),

  mine: async () => unwrap(await api.get<ApiResponse<Loan[]>>(`${base}/me`)),
  /** Withdraws the signed-in employee's own request while it still waits for approval. */
  withdraw: async (id: number) => unwrap(await api.post<ApiResponse<Loan>>(`${base}/me/${id}/withdraw`, null, silent)),
  apply: async (input: LoanApplication) => unwrap(await api.post<ApiResponse<Loan>>(`${base}/me`, input, silent)),
};
