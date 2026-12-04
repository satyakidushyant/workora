import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import { cleanQuery } from '../format';
import type { AttendanceReport, AttritionReport, HeadcountReport, LeaveReport, PayrollReport, ReportKind, ReportOptions, ReportQuery } from '../types';

const base = '/api/v1/reports';

/** The standard reports of the active company (or every company of the caller), and their Excel files. */
export const reportService = {
  options: async () => unwrap(await api.get<ApiResponse<ReportOptions>>(`${base}/options`)),
  headcount: async (q: ReportQuery) => unwrap(await api.get<ApiResponse<HeadcountReport>>(`${base}/headcount`, { params: cleanQuery(q) })),
  attrition: async (q: ReportQuery) => unwrap(await api.get<ApiResponse<AttritionReport>>(`${base}/attrition`, { params: cleanQuery(q) })),
  leave: async (q: ReportQuery) => unwrap(await api.get<ApiResponse<LeaveReport>>(`${base}/leave`, { params: cleanQuery(q) })),
  attendance: async (q: ReportQuery) => unwrap(await api.get<ApiResponse<AttendanceReport>>(`${base}/attendance`, { params: cleanQuery(q) })),
  payroll: async (q: ReportQuery) => unwrap(await api.get<ApiResponse<PayrollReport>>(`${base}/payroll`, { params: cleanQuery(q) })),

  /** Saves a report as an .xlsx file under the name the server gives it. */
  download: async (kind: ReportKind, q: ReportQuery) => {
    const res = await api.get<Blob>(`${base}/${kind}/export`, { params: cleanQuery(q), responseType: 'blob', silent: true, timeout: 120_000 });
    if (res.data.type.includes('json')) {
      const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
      throw new ApiError(body.message || 'The file could not be made.', res.status);
    }
    const disposition = String(res.headers['content-disposition'] ?? '');
    const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? `${kind}.xlsx`;
    const url = URL.createObjectURL(res.data);
    Object.assign(document.createElement('a'), { href: url, download: decodeURIComponent(name) }).click();
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
  },
};
