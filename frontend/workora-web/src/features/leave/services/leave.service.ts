import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { ApplyLeaveInput, EncashmentAction, EncashmentStatusCode, LeaveAccrualResult, LeaveBalance, LeaveCalendarItem, LeaveEncashment, LeaveEncashmentList, LeaveEncashmentOptions, LeaveRequest, LeaveRequestQuery, LeaveStatusCode, LeaveType, LeaveTypeInput, LeaveYearPick } from '../types';

const base = '/api/v1/leave';
const silent = { silent: true };

/** A year as `year`, a day as `date` (the server finds its leave year). */
const yearParams = (pick: LeaveYearPick) => (typeof pick === 'string' ? { date: pick } : { year: pick });

/** Leave requests, balances, types and calendar of the active company. */
export const leaveService = {
  requests: async (q: LeaveRequestQuery) => unwrap(await api.get<ApiResponse<PagedResult<LeaveRequest>>>(`${base}/requests`, { params: q })),
  myRequests: async (q: { pageNumber: number; pageSize: number; status?: LeaveStatusCode }) =>
    unwrap(await api.get<ApiResponse<PagedResult<LeaveRequest>>>(`${base}/requests/mine`, { params: q })),
  apply: async (input: ApplyLeaveInput) => unwrap(await api.post<ApiResponse<LeaveRequest>>(`${base}/requests`, input, silent)),
  approve: async (id: number, comments: string | null) =>
    unwrap(await api.patch<ApiResponse<LeaveRequest>>(`${base}/requests/${id}/approve`, { id, comments }, silent)),
  reject: async (id: number, comments: string | null) =>
    unwrap(await api.patch<ApiResponse<LeaveRequest>>(`${base}/requests/${id}/reject`, { id, comments }, silent)),
  cancel: async (id: number) => unwrap(await api.patch<ApiResponse<LeaveRequest>>(`${base}/requests/${id}/cancel`, undefined, silent)),

  balances: async (employeeId: number, pick: LeaveYearPick) =>
    unwrap(await api.get<ApiResponse<LeaveBalance[]>>(`${base}/balances/${employeeId}`, { params: yearParams(pick) })),
  myBalances: async (pick: LeaveYearPick) => unwrap(await api.get<ApiResponse<LeaveBalance[]>>(`${base}/balances/me`, { params: yearParams(pick) })),
  setAllocation: async (employeeId: number, leaveTypeId: number, year: number, allocatedDays: number) =>
    unwrap(await api.put<ApiResponse<LeaveBalance>>(`${base}/balances/${employeeId}/${leaveTypeId}`, { employeeId, leaveTypeId, year, allocatedDays }, silent)),

  types: async () => unwrap(await api.get<ApiResponse<LeaveType[]>>(`${base}/types`)),
  createType: async (companyId: number, input: LeaveTypeInput) => unwrap(await api.post<ApiResponse<LeaveType>>(`${base}/types`, { companyId, ...input }, silent)),
  updateType: async (id: number, input: LeaveTypeInput & { isActive: boolean }) =>
    unwrap(await api.put<ApiResponse<LeaveType>>(`${base}/types/${id}`, { id, ...input }, silent)),
  encashments: async (status?: EncashmentStatusCode) =>
    unwrap(await api.get<ApiResponse<LeaveEncashmentList>>(`${base}/encashments`, { params: { status } })),
  encashmentOptions: async () => unwrap(await api.get<ApiResponse<LeaveEncashmentOptions>>(`${base}/encashments/options`)),
  askEncashment: async (v: { leaveTypeId: number; days: number; reason?: string }) =>
    unwrap(await api.post<ApiResponse<LeaveEncashment>>(`${base}/encashments`, { ...v, reason: v.reason || null }, silent)),
  actOnEncashment: async (id: number, action: EncashmentAction, note: string | null) =>
    unwrap(await api.post<ApiResponse<LeaveEncashment>>(`${base}/encashments/${id}/${action}`, action === 'cancel' ? undefined : { note }, silent)),
  runAccrual: async () => unwrap(await api.post<ApiResponse<LeaveAccrualResult>>(`${base}/accrual/run`, undefined, silent)),

  calendar: async (startDate: string, endDate: string, includePending: boolean) =>
    unwrap(await api.get<ApiResponse<LeaveCalendarItem[]>>(`${base}/calendar`, { params: { startDate, endDate, includePending } })),
};
