import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import { cleanQuery } from '../format';
import type { AuditEntry, AuditOptions, AuditPage, AuditQuery, AuditRetention, SignInPage, SignInQuery } from '../types';

const base = '/api/v1/audit-logs';

/** Downloads a file and saves it under the name the server gives it; a JSON body is the server's reason it could not. */
async function saveFile(url: string, params: object | undefined, fallbackName: string) {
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

/** The organization's audit trail and sign-in history. */
export const auditService = {
  list: async (q: AuditQuery) => unwrap(await api.get<ApiResponse<AuditPage>>(base, { params: cleanQuery(q) })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<AuditEntry>>(`${base}/${id}`)),
  options: async () => unwrap(await api.get<ApiResponse<AuditOptions>>(`${base}/options`)),
  /** A record's history, newest first (at most 200 entries). */
  history: async (entityName: string, entityId: string) =>
    unwrap(await api.get<ApiResponse<AuditEntry[]>>(`${base}/history/${encodeURIComponent(entityName)}/${encodeURIComponent(entityId)}`)),
  signIns: async (q: SignInQuery) => unwrap(await api.get<ApiResponse<SignInPage>>(`${base}/sign-ins`, { params: cleanQuery(q) })),

  /** Saves the matching entries as an .xlsx file under the name the server gives it. */
  download: (q: AuditQuery) => saveFile(`${base}/export`, cleanQuery({ ...q, pageNumber: undefined, pageSize: undefined }), 'audit-log.xlsx'),

  /** The keep period, what is due and the archives. */
  retention: async () => unwrap(await api.get<ApiResponse<AuditRetention>>(`${base}/retention`)),
  /** Owner only: keep the live log for this many months (12 to 96). */
  saveRetention: async (keepMonths: number) => api.put<ApiResponse<AuditRetention>>(`${base}/retention`, { keepMonths }).then((r) => r.data),
  /** Owner only: archive every due month now instead of waiting for the nightly run. */
  runArchive: async () => api.post<ApiResponse<AuditRetention>>(`${base}/archives/run`, {}, { timeout: 300_000 }).then((r) => r.data),
  /** Saves an archive's zip; refused if the stored file no longer matches its hash. */
  downloadArchive: (id: number) => saveFile(`${base}/archives/${id}/download`, undefined, 'audit-archive.zip'),
};
