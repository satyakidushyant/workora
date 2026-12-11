import { api } from '@workora/shared/lib/axios';
import type { MyAttendanceCalendar } from '@/features/my/calendar';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { CheckInOptions } from '@/features/attendance/punch';
import type { AttendanceRecord, AttendanceSummary, Correction, CorrectionStatusCode } from '@/features/attendance/types';
import type { EmployeeDetail } from '@/features/employees/types';

const silent = { silent: true };

/** What goes with a check-in or check-out when the company asks for it (FR-17.1). */
export interface PunchCaptureInput {
  latitude?: number;
  longitude?: number;
  accuracy?: number | null;
  selfie?: Blob | null;
}

/** Sends a punch: as JSON, or as a form when there is a selfie. */
async function punch(path: string, c: PunchCaptureInput) {
  if (c.selfie) {
    const form = new FormData();
    if (c.latitude != null && c.longitude != null) {
      form.append('latitude', String(c.latitude));
      form.append('longitude', String(c.longitude));
      if (c.accuracy != null) form.append('accuracy', String(c.accuracy));
    }
    form.append('selfie', c.selfie, 'selfie.jpg');
    return unwrap(await api.post<ApiResponse<AttendanceRecord>>(`${path}/form`, form, { ...silent, timeout: 120_000 }));
  }
  return unwrap(await api.post<ApiResponse<AttendanceRecord>>(path, { latitude: c.latitude, longitude: c.longitude, accuracy: c.accuracy }, silent));
}

/** Self-service calls: every one acts on the signed-in employee only. */
export const myService = {
  today: async () => unwrap(await api.get<ApiResponse<AttendanceRecord | null>>('/api/v1/attendance/today')),
  checkIn: (capture: PunchCaptureInput = {}) => punch('/api/v1/attendance/check-in', capture),
  checkOut: (capture: PunchCaptureInput = {}) => punch('/api/v1/attendance/check-out', capture),
  checkInOptions: async () => unwrap(await api.get<ApiResponse<CheckInOptions>>('/api/v1/attendance/check-in-options')),
  attendance: async (startDate: string, endDate: string) =>
    unwrap(await api.get<ApiResponse<AttendanceRecord[]>>('/api/v1/attendance/me', { params: { startDate, endDate } })),
  place: async (latitude: number, longitude: number) =>
    unwrap(await api.get<ApiResponse<{ address: string | null }>>('/api/v1/attendance/place', { params: { latitude, longitude }, silent: true })).address,
  calendar: async (year: number, month: number) =>
    unwrap(await api.get<ApiResponse<MyAttendanceCalendar>>('/api/v1/attendance/me/calendar', { params: { year, month } })),
  summary: async (year: number, month: number) =>
    unwrap(await api.get<ApiResponse<AttendanceSummary>>('/api/v1/attendance/me/summary', { params: { year, month } })),
  corrections: async (q: { pageNumber: number; pageSize: number; status?: CorrectionStatusCode }) =>
    unwrap(await api.get<ApiResponse<PagedResult<Correction>>>('/api/v1/attendance/corrections/mine', { params: q })),
  /** Withdraws the signed-in employee's own correction request while it still waits for a decision. */
  withdrawCorrection: async (id: number) =>
    unwrap(await api.post<ApiResponse<boolean>>(`/api/v1/attendance/corrections/mine/${id}/withdraw`, null, silent)),
  requestCorrection: async (recordId: number, input: { requestedCheckInTime: string | null; requestedCheckOutTime: string | null; reason: string }) =>
    unwrap(await api.post<ApiResponse<boolean>>(`/api/v1/attendance/${recordId}/correction`, { attendanceRecordId: recordId, ...input }, silent)),

  profile: async () => unwrap(await api.get<ApiResponse<EmployeeDetail>>('/api/v1/employees/me')),
  updateProfile: async (phone: string | null, address: string | null) =>
    unwrap(await api.put<ApiResponse<EmployeeDetail>>('/api/v1/employees/me', { phone, address }, silent)),
  changePassword: async (oldPassword: string, newPassword: string) =>
    unwrap(await api.post<ApiResponse<unknown>>('/api/v1/auth/change-password', { oldPassword, newPassword }, silent)),
};
