import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { OvertimeInput, OvertimePage, OvertimeQuery, OvertimeRegister, OvertimeRegisterFile, OvertimeRequest } from '../types';

const base = '/api/v1/overtime';
const silent = { silent: true };
const withSeconds = (t: string) => (t.length === 5 ? `${t}:00` : t);

/** Overtime requests of the active company. */
export const overtimeService = {
  list: async (q: OvertimeQuery) => unwrap(await api.get<ApiResponse<OvertimePage>>(base, { params: q })),
  approve: async (id: number, comments?: string) =>
    unwrap(await api.post<ApiResponse<OvertimeRequest>>(`${base}/${id}/approve`, { comments: comments || null }, silent)),
  reject: async (id: number, comments: string) =>
    unwrap(await api.post<ApiResponse<OvertimeRequest>>(`${base}/${id}/reject`, { comments }, silent)),

  /** The active company's overtime pay register for a month. */
  register: async (year: number, month: number) =>
    unwrap(await api.get<ApiResponse<OvertimeRegister>>(`${base}/register`, { params: { year, month } })),
  registerFile: async (year: number, month: number) =>
    unwrap(await api.get<ApiResponse<OvertimeRegisterFile>>(`${base}/register/export`, { params: { year, month }, ...silent })),

  mine: async () => unwrap(await api.get<ApiResponse<OvertimeRequest[]>>(`${base}/me`)),
  request: async (input: OvertimeInput) => unwrap(await api.post<ApiResponse<OvertimeRequest>>(`${base}/me`,
    { ...input, startTime: withSeconds(input.startTime), endTime: withSeconds(input.endTime) }, silent)),
  cancel: async (id: number) => unwrap(await api.post<ApiResponse<OvertimeRequest>>(`${base}/me/${id}/cancel`, null, silent)),
};
