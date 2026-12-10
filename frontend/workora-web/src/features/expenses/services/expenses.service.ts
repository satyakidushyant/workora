import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { ExpenseClaim, ExpenseQuery, ExpenseSubmission } from '../types';

const base = '/api/v1/expenses';
const silent = { silent: true };

/** Expense claims of the active company. */
export const expensesService = {
  list: async (q: ExpenseQuery) => unwrap(await api.get<ApiResponse<PagedResult<ExpenseClaim>>>(base, { params: q })),
  managerApprove: async (id: number) => unwrap(await api.post<ApiResponse<ExpenseClaim>>(`${base}/${id}/approve`, null, silent)),
  financeApprove: async (id: number) => unwrap(await api.post<ApiResponse<ExpenseClaim>>(`${base}/${id}/finance-approve`, null, silent)),
  reject: async (id: number, reason: string) =>
    unwrap(await api.post<ApiResponse<ExpenseClaim>>(`${base}/${id}/reject`, { reason }, silent)),

  mine: async () => unwrap(await api.get<ApiResponse<ExpenseClaim[]>>(`${base}/me`)),
  /** Withdraws the signed-in employee's own claim while it still waits for a decision. */
  withdraw: async (id: number) => unwrap(await api.post<ApiResponse<ExpenseClaim>>(`${base}/me/${id}/withdraw`, null, silent)),
  submit: async (input: ExpenseSubmission) => {
    const form = new FormData();
    form.append('category', String(input.category));
    form.append('expenseDate', input.expenseDate);
    form.append('amount', String(input.amount));
    if (input.merchantName) form.append('merchantName', input.merchantName);
    form.append('description', input.description);
    if (input.receipt) form.append('receipt', input.receipt, input.receipt.name);
    return unwrap(await api.post<ApiResponse<ExpenseClaim>>(`${base}/me`, form, { ...silent, timeout: 120_000 }));
  },

  /** Opens a claim's receipt in a new tab. */
  openReceipt: async (id: number) => {
    // Open the tab first so the browser does not treat it as a pop-up after the await.
    const tab = window.open('', '_blank');
    try {
      const res = await api.get<Blob>(`${base}/${id}/receipt`, { responseType: 'blob', ...silent });
      if (res.data.type.includes('json')) {
        const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
        throw new ApiError(body.message || 'The receipt could not be found.', res.status);
      }
      const url = URL.createObjectURL(res.data);
      if (tab) tab.location.href = url;
      else Object.assign(document.createElement('a'), { href: url, target: '_blank', rel: 'noopener' }).click();
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (e) {
      tab?.close();
      throw e;
    }
  },
};
