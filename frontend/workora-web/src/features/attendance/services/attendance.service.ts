import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { AttendanceRecord, AttendanceSummary, Correction, CorrectionQuery, DailyQuery, DailyRow, LiveStatus, MarkInput } from '../types';

const base = '/api/v1/attendance';
const silent = { silent: true };

export const attendanceService = {
  /** A check-in or check-out selfie as an object URL, fetched with the caller's sign-in; the caller revokes it. */
  selfieUrl: async (recordId: number, side: 'in' | 'out') => {
    const res = await api.get<Blob>(`${base}/records/${recordId}/selfie/${side}`, { responseType: 'blob', ...silent });
    if (res.data.type.includes('json')) {
      const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
      throw new ApiError(body.message || 'The selfie could not be found.', res.status);
    }
    return URL.createObjectURL(res.data);
  },
  daily: async (q: DailyQuery) => unwrap(await api.get<ApiResponse<PagedResult<DailyRow>>>(`${base}/daily`, { params: q })),
  live: async () => unwrap(await api.get<ApiResponse<LiveStatus>>(`${base}/live-status`)),
  history: async (employeeId: number, startDate: string, endDate: string) =>
    unwrap(await api.get<ApiResponse<AttendanceRecord[]>>(`${base}/${employeeId}`, { params: { startDate, endDate } })),
  summary: async (employeeId: number, year: number, month: number) =>
    unwrap(await api.get<ApiResponse<AttendanceSummary>>(`${base}/summary`, { params: { employeeId, year, month } })),
  corrections: async (q: CorrectionQuery) => unwrap(await api.get<ApiResponse<PagedResult<Correction>>>(`${base}/corrections`, { params: q })),
  /** Approves; the message says whether the day was corrected or the request now waits for HR. */
  approve: async (id: number, remarks: string | null) => {
    const res = await api.patch<ApiResponse<boolean>>(`${base}/corrections/${id}/approve`, { id, remarks }, silent);
    unwrap(res);
    return res.data.message;
  },
  reject: async (id: number, remarks: string | null) => unwrap(await api.patch<ApiResponse<boolean>>(`${base}/corrections/${id}/reject`, { id, remarks }, silent)),
  mark: async (input: MarkInput) => unwrap(await api.post<ApiResponse<AttendanceRecord>>(`${base}/manual`, input, silent)),
};
