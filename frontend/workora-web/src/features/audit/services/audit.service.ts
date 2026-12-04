import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import { cleanQuery } from '../format';
import type { AuditEntry, AuditOptions, AuditPage, AuditQuery, SignInPage, SignInQuery } from '../types';

const base = '/api/v1/audit-logs';

/** The organization's audit trail and sign-in history. */
export const auditService = {
  list: async (q: AuditQuery) => unwrap(await api.get<ApiResponse<AuditPage>>(base, { params: cleanQuery(q) })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<AuditEntry>>(`${base}/${id}`)),
  options: async () => unwrap(await api.get<ApiResponse<AuditOptions>>(`${base}/options`)),
  signIns: async (q: SignInQuery) => unwrap(await api.get<ApiResponse<SignInPage>>(`${base}/sign-ins`, { params: cleanQuery(q) })),

  /** Saves the matching entries as an .xlsx file under the name the server gives it. */
  download: async (q: AuditQuery) => {
    const filters = { ...q, pageNumber: undefined, pageSize: undefined };
    const res = await api.get<Blob>(`${base}/export`, { params: cleanQuery(filters), responseType: 'blob', silent: true, timeout: 120_000 });
    if (res.data.type.includes('json')) {
      const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
      throw new ApiError(body.message || 'The file could not be made.', res.status);
    }
    const disposition = String(res.headers['content-disposition'] ?? '');
    const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? 'audit-log.xlsx';
    const url = URL.createObjectURL(res.data);
    Object.assign(document.createElement('a'), { href: url, download: decodeURIComponent(name) }).click();
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  },
};
