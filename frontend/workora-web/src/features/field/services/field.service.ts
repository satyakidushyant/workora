import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { FieldBoard, FieldDay, FieldFileKindCode, FieldVisit, FieldVisitPage, FieldVisitQuery, PingInput } from '../types';

const base = '/api/v1/field';
const silent = { silent: true };

/** Where a signature or photo was taken, and who signed. */
export interface FileExtras {
  signedBy?: string;
  latitude?: number | null;
  longitude?: number | null;
}

/** Field visits, locations, the board and visit lists of the active company. */
export const fieldService = {
  myDay: async (date: string) => unwrap(await api.get<ApiResponse<FieldDay>>(`${base}/me`, { params: { date } })),
  checkIn: async (body: { clientName: string; purpose: string; address: string | null; latitude: number; longitude: number; accuracyMeters: number | null }) =>
    unwrap(await api.post<ApiResponse<FieldVisit>>(`${base}/visits`, body)),
  checkOut: async (id: number, body: { notes: string | null; latitude: number | null; longitude: number | null }) =>
    unwrap(await api.post<ApiResponse<FieldVisit>>(`${base}/visits/${id}/check-out`, body)),
  /** Silent: a failed send is retried with the next one. */
  ping: async (pings: PingInput[]) =>
    unwrap(await api.post<ApiResponse<{ recorded: number; skipped: number }>>(`${base}/pings`, { pings }, { silent: true })),
  board: async (date: string) => unwrap(await api.get<ApiResponse<FieldBoard>>(`${base}/board`, { params: { date } })),
  day: async (employeeId: number, date: string) => unwrap(await api.get<ApiResponse<FieldDay>>(`${base}/days/${employeeId}`, { params: { date } })),
  visits: async (q: FieldVisitQuery) => unwrap(await api.get<ApiResponse<FieldVisitPage>>(`${base}/visits`, { params: q })),

  /** Adds the client's signature (in place of an earlier one) or a photo to the caller's visit. */
  addFile: async (visitId: number, kind: FieldFileKindCode, file: Blob, name: string, extras: FileExtras = {}) => {
    const form = new FormData();
    form.append('kind', String(kind));
    form.append('file', file, name);
    if (extras.signedBy) form.append('signedBy', extras.signedBy);
    if (extras.latitude != null && extras.longitude != null) {
      form.append('latitude', String(extras.latitude));
      form.append('longitude', String(extras.longitude));
    }
    return unwrap(await api.post<ApiResponse<FieldVisit>>(`${base}/visits/${visitId}/files`, form, { ...silent, timeout: 120_000 }));
  },
  removeFile: async (visitId: number, fileId: number) => unwrap(await api.delete<ApiResponse<FieldVisit>>(`${base}/visits/${visitId}/files/${fileId}`, silent)),
  /** The image as an object URL, fetched with the caller's sign-in; the caller revokes it. */
  fileUrl: async (visitId: number, fileId: number) => {
    const res = await api.get<Blob>(`${base}/visits/${visitId}/files/${fileId}`, { responseType: 'blob', ...silent });
    if (res.data.type.includes('json')) {
      const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
      throw new ApiError(body.message || 'The image could not be found.', res.status);
    }
    return URL.createObjectURL(res.data);
  },
};
