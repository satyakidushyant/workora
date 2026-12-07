import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import { cleanQuery } from '../format';
import type {
  AttendanceReport, AttritionReport, HeadcountReport, LeaveReport, PayrollReport, ReportBuilderOptions, ReportBuilderResult, ReportDefinition, ReportKind,
  ReportOptions, ReportQuery, SavedReport,
} from '../types';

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
    await saveFile(res.data, res.status, res.headers['content-disposition'], `${kind}.xlsx`);
  },

  // The report builder
  builderOptions: async () => unwrap(await api.get<ApiResponse<ReportBuilderOptions>>(`${base}/builder/options`)),
  runBuilder: async (definition: ReportDefinition, allCompanies: boolean) =>
    unwrap(await api.post<ApiResponse<ReportBuilderResult>>(`${base}/builder/run`, { definition, allCompanies }, { silent: true, timeout: 120_000 })),
  /** Saves a builder report with every row as an .xlsx file. */
  downloadBuilder: async (definition: ReportDefinition, allCompanies: boolean, name?: string) => {
    const res = await api.post<Blob>(`${base}/builder/export`, { definition, allCompanies, name: name ?? null }, { responseType: 'blob', silent: true, timeout: 120_000 });
    await saveFile(res.data, res.status, res.headers['content-disposition'], 'report.xlsx');
  },
  save: async (body: { name: string; isShared: boolean; definition: ReportDefinition }) =>
    unwrap(await api.post<ApiResponse<SavedReport>>(`${base}/builder/saved`, { id: null, ...body }, { silent: true })),
  updateSaved: async (id: number, body: { name: string; isShared: boolean; definition: ReportDefinition }) =>
    unwrap(await api.put<ApiResponse<SavedReport>>(`${base}/builder/saved/${id}`, { id, ...body }, { silent: true })),
  deleteSaved: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/builder/saved/${id}`)),
};

/** Saves a downloaded .xlsx under the name the server gives it; a JSON body is the server saying why it could not. */
async function saveFile(data: Blob, status: number, disposition: unknown, fallback: string) {
  if (data.type.includes('json')) {
    const body = JSON.parse(await data.text()) as ApiResponse<unknown>;
    throw new ApiError(body.message || 'The file could not be made.', status, body.errorCode ?? null, body.errors ?? []);
  }
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(String(disposition ?? ''))?.[1] ?? fallback;
  const url = URL.createObjectURL(data);
  Object.assign(document.createElement('a'), { href: url, download: decodeURIComponent(name) }).click();
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}
