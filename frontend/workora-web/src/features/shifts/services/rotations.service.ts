import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { RosterGrid, Rotation, RotationAssignInput, RotationInput, RotationMember } from '../types';

const base = '/api/v1/shift-rosters';
const silent = { silent: true };

/** Rotating rosters of the active company, the people on them and the monthly grid. */
export const rotationsService = {
  list: async () => unwrap(await api.get<ApiResponse<Rotation[]>>(base)),
  create: async (input: RotationInput) => unwrap(await api.post<ApiResponse<Rotation>>(base, input, silent)),
  update: async (uuid: string, input: RotationInput) => unwrap(await api.put<ApiResponse<Rotation>>(`${base}/${uuid}`, input, silent)),
  remove: async (uuid: string) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${uuid}`, silent)),
  members: async (uuid: string) => unwrap(await api.get<ApiResponse<RotationMember[]>>(`${base}/${uuid}/employees`)),
  assign: async (uuid: string, input: RotationAssignInput) =>
    unwrap(await api.post<ApiResponse<{ assigned: number; filledUntil: string }>>(`${base}/${uuid}/assign`, input, silent)),
  end: async (memberId: number, endDate: string) =>
    unwrap(await api.post<ApiResponse<RotationMember>>(`${base}/assignments/${memberId}/end`, { endDate }, silent)),
  grid: async (year: number, month: number, departmentId: number | null) =>
    unwrap(await api.get<ApiResponse<RosterGrid>>('/api/v1/shifts/roster/grid', { params: { year, month, departmentId: departmentId ?? undefined } })),
};
