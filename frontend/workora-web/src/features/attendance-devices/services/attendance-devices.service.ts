import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import { cleanQuery } from '@/features/audit/format';
import type { AttendanceDevice, DeviceInput, DevicePunch, IssuedDeviceKey, PunchBatchResult, PunchPage, PunchQuery } from '../types';

const base = '/api/v1/attendance-devices';
const silent = { silent: true };

/** The active company's attendance devices and received punches (holders of attendance.manage). */
export const attendanceDevicesService = {
  list: async () => unwrap(await api.get<ApiResponse<AttendanceDevice[]>>(base)),
  register: async (input: DeviceInput) => unwrap(await api.post<ApiResponse<IssuedDeviceKey>>(base, input, silent)),
  update: async (id: number, input: DeviceInput) => unwrap(await api.put<ApiResponse<AttendanceDevice>>(`${base}/${id}`, { id, ...input }, silent)),
  rotateKey: async (id: number) => unwrap(await api.post<ApiResponse<IssuedDeviceKey>>(`${base}/${id}/rotate-key`, {}, silent)),
  setActive: async (id: number, active: boolean) =>
    unwrap(await api.post<ApiResponse<AttendanceDevice>>(`${base}/${id}/${active ? 'activate' : 'deactivate'}`, {}, silent)),
  punches: async (q: PunchQuery) => unwrap(await api.get<ApiResponse<PunchPage>>(`${base}/punches`, { params: cleanQuery(q) })),
  upload: async (deviceId: number | null, punches: DevicePunch[]) =>
    unwrap(await api.post<ApiResponse<PunchBatchResult>>(`${base}/punches/upload`, { deviceId, punches }, silent)),
};
