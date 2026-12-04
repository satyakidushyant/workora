import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { FieldBoard, FieldDay, FieldVisit, FieldVisitPage, FieldVisitQuery, PingInput } from '../types';

const base = '/api/v1/field';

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
};
