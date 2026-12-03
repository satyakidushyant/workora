import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { RosterRow, Shift, ShiftInput, ShiftQuery } from '../types';

const base = '/api/v1/shifts';
const silent = { silent: true };

/** Shift definitions and assignments of the active company. */
export const shiftsService = {
  list: async (q: ShiftQuery) => unwrap(await api.get<ApiResponse<PagedResult<Shift>>>(base, { params: q })),
  create: async (companyId: number, input: ShiftInput) => unwrap(await api.post<ApiResponse<Shift>>(base, { companyId, ...input }, silent)),
  update: async (id: number, input: ShiftInput) => unwrap(await api.put<ApiResponse<Shift>>(`${base}/${id}`, { id, ...input }, silent)),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${id}`, silent)),

  roster: async (year: number, month: number) => unwrap(await api.get<ApiResponse<RosterRow[]>>(`${base}/roster`, { params: { year, month } })),
  assign: async (employeeId: number, shiftId: number, effectiveFrom: string, effectiveTo: string | null) =>
    unwrap(await api.post<ApiResponse<boolean>>(`${base}/assign`, { employeeId, shiftId, effectiveFrom, effectiveTo }, silent)),
  assignMany: async (employeeIds: number[], shiftId: number, effectiveFrom: string, effectiveTo: string | null) =>
    unwrap(await api.post<ApiResponse<boolean>>(`${base}/roster/assign`, { employeeIds, shiftId, effectiveFrom, effectiveTo }, silent)),
  unassign: async (employeeId: number, effectiveTo: string) =>
    unwrap(await api.post<ApiResponse<boolean>>(`${base}/unassign`, { employeeId, effectiveTo }, silent)),
};
