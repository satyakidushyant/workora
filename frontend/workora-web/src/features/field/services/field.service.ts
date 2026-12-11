import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { FieldBoard, FieldDay, FieldFileKindCode, FieldVisit, FieldVisitPage, FieldVisitQuery, MyTravelAllowance, PingInput, TravelAllowanceReport } from '../types';

const base = '/api/v1/field';
const silent = { silent: true };

/** Where a signature or photo was taken, and who signed. */
export interface FileExtras {
  signedBy?: string;
  latitude?: number | null;
  longitude?: number | null;
}

/** Downloads a file and saves it under the name the server gives it; a JSON body is the server's reason it could not. */
async function saveFile(url: string, params: object, fallbackName: string) {
  const res = await api.get<Blob>(url, { params, responseType: 'blob', silent: true, timeout: 120_000 });
  if (res.data.type.includes('json')) {
    const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
    throw new ApiError(body.message || 'The file could not be made.', res.status);
  }
  const disposition = String(res.headers['content-disposition'] ?? '');
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? fallbackName;
  const href = URL.createObjectURL(res.data);
  Object.assign(document.createElement('a'), { href, download: decodeURIComponent(name) }).click();
  setTimeout(() => URL.revokeObjectURL(href), 60_000);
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
  board: async (date: string, allCompanies = false) =>
    unwrap(await api.get<ApiResponse<FieldBoard>>(`${base}/board`, { params: allCompanies ? { date, allCompanies: true } : { date } })),
  day: async (employeeId: number, date: string) => unwrap(await api.get<ApiResponse<FieldDay>>(`${base}/days/${employeeId}`, { params: { date } })),
  visits: async (q: FieldVisitQuery) => unwrap(await api.get<ApiResponse<FieldVisitPage>>(`${base}/visits`, { params: q })),

  /** Travel allowance (FR-27.3). */
  travel: async (year: number, month: number) =>
    unwrap(await api.get<ApiResponse<TravelAllowanceReport>>(`${base}/travel-allowance`, { params: { year, month } })),
  travelExport: (year: number, month: number) =>
    saveFile(`${base}/travel-allowance/export`, { year, month }, `travel-allowance-${year}-${String(month).padStart(2, '0')}.xlsx`),
  myTravel: async (year: number, month: number) =>
    unwrap(await api.get<ApiResponse<MyTravelAllowance>>(`${base}/travel-allowance/mine`, { params: { year, month } })),
  claimTravel: async (year: number, month: number) =>
    unwrap(await api.post<ApiResponse<MyTravelAllowance>>(`${base}/travel-allowance/mine/claim`, { year, month }, silent)),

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
