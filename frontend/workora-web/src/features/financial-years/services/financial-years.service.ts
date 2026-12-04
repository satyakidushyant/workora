import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { FinancialYear, FinancialYearInput, FinancialYearList } from '../types';

const base = '/api/v1/financial-years';

/** The active company's financial years. */
export const financialYearsService = {
  list: async () => unwrap(await api.get<ApiResponse<FinancialYearList>>(base)),
  create: async (y: FinancialYearInput) => unwrap(await api.post<ApiResponse<FinancialYear>>(base, y)),
  update: async (id: number, y: FinancialYearInput) => unwrap(await api.put<ApiResponse<FinancialYear>>(`${base}/${id}`, y)),
  makeCurrent: async (id: number) => unwrap(await api.patch<ApiResponse<FinancialYear>>(`${base}/${id}/current`)),
  close: async (id: number) => unwrap(await api.patch<ApiResponse<FinancialYear>>(`${base}/${id}/close`)),
  reopen: async (id: number) => unwrap(await api.patch<ApiResponse<FinancialYear>>(`${base}/${id}/reopen`)),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${id}`)),
};
