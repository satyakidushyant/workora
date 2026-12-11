import { isAxiosError } from 'axios';
import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { PunchCaptureInput } from '@/features/my/services/my.service';
import type { IssuedQrLink, QrDisplayCode, QrPoint, QrPointInput, QrPunchResult } from '../types';

const base = '/api/v1/qr-points';
const silent = { silent: true };

/** The active company's QR points (holders of attendance.manage). */
export const qrPointsService = {
  list: async () => unwrap(await api.get<ApiResponse<QrPoint[]>>(base)),
  create: async (input: QrPointInput) => unwrap(await api.post<ApiResponse<IssuedQrLink>>(base, input, silent)),
  update: async (uuid: string, input: QrPointInput) => unwrap(await api.put<ApiResponse<QrPoint>>(`${base}/${uuid}`, input, silent)),
  newLink: async (uuid: string) => unwrap(await api.post<ApiResponse<IssuedQrLink>>(`${base}/${uuid}/new-link`, {}, silent)),
  setActive: async (uuid: string, active: boolean) =>
    unwrap(await api.post<ApiResponse<QrPoint>>(`${base}/${uuid}/${active ? 'activate' : 'deactivate'}`, {}, silent)),

  /** The signed-in employee scanned a code: check in, or out. With a selfie the punch goes as a form. */
  punch: async (code: string, c: PunchCaptureInput) => {
    const form = new FormData();
    form.append('code', code);
    if (c.latitude != null && c.longitude != null) {
      form.append('latitude', String(c.latitude));
      form.append('longitude', String(c.longitude));
      if (c.accuracy != null) form.append('accuracy', String(c.accuracy));
    }
    if (c.selfie) form.append('selfie', c.selfie, 'selfie.jpg');
    return unwrap(await api.post<ApiResponse<QrPunchResult>>('/api/v1/attendance/qr-punch', form, { ...silent, timeout: 120_000 }));
  },
};

export class QrDisplayRefused extends Error {}

/** The gate screen's current code. No sign-in: the display key is the only credential, sent as a header. */
export async function fetchDisplayCode(displayKey: string, signal?: AbortSignal): Promise<QrDisplayCode> {
  try {
    const res = await api.get<ApiResponse<QrDisplayCode>>(`${base}/display/code`,
      { headers: { 'X-QR-Point-Key': displayKey }, signal, skipAuthRefresh: true, silent: true });
    if (!res.data.isSuccess || !res.data.data) throw new QrDisplayRefused(res.data.message ?? '');
    return res.data.data;
  } catch (e) {
    if (isAxiosError(e) && [401, 403, 404].includes(e.response?.status ?? 0)) throw new QrDisplayRefused();
    throw e;
  }
}
