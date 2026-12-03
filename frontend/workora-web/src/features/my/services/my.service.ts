import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { AttendanceRecord, AttendanceSummary, Correction, CorrectionStatusCode } from '@/features/attendance/types';
import type { EmployeeDetail } from '@/features/employees/types';

const silent = { silent: true };

/** Self-service calls: every one acts on the signed-in employee only. */
export const myService = {
  today: async () => unwrap(await api.get<ApiResponse<AttendanceRecord | null>>('/api/v1/attendance/today')),
  checkIn: async () => unwrap(await api.post<ApiResponse<AttendanceRecord>>('/api/v1/attendance/check-in', {}, silent)),
  checkOut: async () => unwrap(await api.post<ApiResponse<AttendanceRecord>>('/api/v1/attendance/check-out', {}, silent)),
  attendance: async (startDate: string, endDate: string) =>
    unwrap(await api.get<ApiResponse<AttendanceRecord[]>>('/api/v1/attendance/me', { params: { startDate, endDate } })),
  summary: async (year: number, month: number) =>
    unwrap(await api.get<ApiResponse<AttendanceSummary>>('/api/v1/attendance/me/summary', { params: { year, month } })),
  corrections: async (q: { pageNumber: number; pageSize: number; status?: CorrectionStatusCode }) =>
    unwrap(await api.get<ApiResponse<PagedResult<Correction>>>('/api/v1/attendance/corrections/mine', { params: q })),
  requestCorrection: async (recordId: number, input: { requestedCheckInTime: string | null; requestedCheckOutTime: string | null; reason: string }) =>
    unwrap(await api.post<ApiResponse<boolean>>(`/api/v1/attendance/${recordId}/correction`, { attendanceRecordId: recordId, ...input }, silent)),

  profile: async () => unwrap(await api.get<ApiResponse<EmployeeDetail>>('/api/v1/employees/me')),
  updateProfile: async (phone: string | null, address: string | null) =>
    unwrap(await api.put<ApiResponse<EmployeeDetail>>('/api/v1/employees/me', { phone, address }, silent)),
  changePassword: async (oldPassword: string, newPassword: string) =>
    unwrap(await api.post<ApiResponse<unknown>>('/api/v1/auth/change-password', { oldPassword, newPassword }, silent)),
};
