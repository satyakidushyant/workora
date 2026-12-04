import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { EmployeeExit, ExitCandidate, ExitList, MyExit, StartExitInput } from '../types';

const base = '/api/v1/exits';

/** Resignations and exits of the active company. */
export const exitsService = {
  list: async (status: number | null) =>
    unwrap(await api.get<ApiResponse<ExitList>>(base, { params: status ? { status } : undefined })),
  candidates: async () => unwrap(await api.get<ApiResponse<ExitCandidate[]>>(`${base}/candidates`)),
  start: async (input: StartExitInput) => unwrap(await api.post<ApiResponse<EmployeeExit>>(base, input)),
  accept: async (id: number, lastWorkingDay: string, note?: string) =>
    unwrap(await api.post<ApiResponse<EmployeeExit>>(`${base}/${id}/accept`, { lastWorkingDay, note })),
  withdraw: async (id: number, note: string) => unwrap(await api.post<ApiResponse<EmployeeExit>>(`${base}/${id}/withdraw`, { note })),
  markItem: async (id: number, itemId: number, done: boolean, note?: string | null) =>
    unwrap(await api.patch<ApiResponse<EmployeeExit>>(`${base}/${id}/items/${itemId}`, { done, note })),
  complete: async (id: number) => unwrap(await api.post<ApiResponse<EmployeeExit>>(`${base}/${id}/complete`, {})),
  mine: async () => unwrap(await api.get<ApiResponse<MyExit>>(`${base}/me`)),
  resign: async (lastWorkingDay: string, reason: string) => unwrap(await api.post<ApiResponse<MyExit>>(`${base}/me`, { lastWorkingDay, reason })),
  withdrawMine: async () => unwrap(await api.post<ApiResponse<MyExit>>(`${base}/me/withdraw`, {})),
};
