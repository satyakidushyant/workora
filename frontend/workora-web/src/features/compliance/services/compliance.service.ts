import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type {
  BonusReport, DeclarationInput, DeclarationQuery, GratuityReport, MyTaxDeclaration, ReturnKind, StatutoryFile, StatutoryIdsInput, StatutoryReport, TaxDeclaration, TaxProofInput, TdsStatement,
} from '../types';

const base = '/api/v1/compliance';
const silent = { silent: true };
const returnPath: Record<ReturnKind, string> = { ecr: 'epf/ecr', esic: 'esic/monthly-return', pt: 'pt/return' };

/** Downloads a file under the name the server gives it; a JSON answer is the server's reason it could not. */
async function downloadFile(url: string, params: object, fallbackName: string) {
  const res = await api.get<Blob>(url, { params, responseType: 'blob', ...silent, timeout: 60_000 });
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

/** Opens a file from the API in a new tab; a JSON answer is the server's reason it could not. */
async function openFile(url: string) {
  // Open the tab first so the browser does not treat it as a pop-up after the await.
  const tab = window.open('', '_blank');
  try {
    const res = await api.get<Blob>(url, { responseType: 'blob', ...silent });
    if (res.data.type.includes('json')) {
      const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
      throw new ApiError(body.message || 'The file could not be found.', res.status);
    }
    const href = URL.createObjectURL(res.data);
    if (tab) tab.location.href = href;
    else Object.assign(document.createElement('a'), { href, target: '_blank', rel: 'noopener' }).click();
    setTimeout(() => URL.revokeObjectURL(href), 60_000);
  } catch (e) {
    tab?.close();
    throw e;
  }
}

/** Statutory returns, investment declarations and TDS statements of the active company. */
export const complianceService = {
  report: async (month: number, year: number) =>
    unwrap(await api.get<ApiResponse<StatutoryReport>>(`${base}/summary`, { params: { month, year } })),
  returnFile: async (kind: ReturnKind, month: number, year: number) =>
    unwrap(await api.get<ApiResponse<StatutoryFile>>(`${base}/${returnPath[kind]}`, { params: { month, year }, ...silent })),

  declarations: async (q: DeclarationQuery) =>
    unwrap(await api.get<ApiResponse<PagedResult<TaxDeclaration>>>(`${base}/declarations`, { params: q })),
  verify: async (id: string, comments: string | null) =>
    unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/verify`, { comments }, silent)),
  reject: async (id: string, comments: string) =>
    unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/reject`, { comments }, silent)),

  /** Opens a verified declaration again so the employee can change it. */
  reopen: async (id: string) =>
    unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/reopen`, undefined, silent)),

  myDeclaration: async (financialYear: number) =>
    unwrap(await api.get<ApiResponse<MyTaxDeclaration>>(`${base}/declarations/mine`, { params: { financialYear } })),
  submitMyDeclaration: async (input: DeclarationInput) =>
    unwrap(await api.put<ApiResponse<TaxDeclaration>>(`${base}/declarations/mine`, input, silent)),

  /** Uploads a proof for a section of the signed-in employee's declaration (FR-29.5). */
  addMyProof: async (input: TaxProofInput) => {
    const form = new FormData();
    form.append('financialYearStart', String(input.financialYearStart));
    form.append('section', String(input.section));
    form.append('amount', String(input.amount));
    if (input.description?.trim()) form.append('description', input.description.trim());
    form.append('file', input.file, input.file.name);
    return unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/mine/proofs`, form, { ...silent, timeout: 120_000 }));
  },
  deleteMyProof: async (proofId: string) => unwrap(await api.delete<ApiResponse<TaxDeclaration>>(`${base}/declarations/mine/proofs/${proofId}`, silent)),
  openMyProof: (proofId: string) => openFile(`${base}/declarations/mine/proofs/${proofId}/file`),
  openProof: (id: string, proofId: string) => openFile(`${base}/declarations/${id}/proofs/${proofId}/file`),
  verifyProof: async (id: string, proofId: string) =>
    unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/proofs/${proofId}/verify`, {}, silent)),
  rejectProof: async (id: string, proofId: string, comments: string) =>
    unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/proofs/${proofId}/reject`, { comments }, silent)),
  closeProofs: async (id: string) => unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/proofs/close`, undefined, silent)),
  reopenProofs: async (id: string) => unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/proofs/reopen`, undefined, silent)),

  /** The working copy of Form 16 (Form 130 from 2026-27) as a PDF: an employee's, or the signed-in employee's own (FR-29.6). */
  form16: (employeeId: string | 'mine', financialYear: number) =>
    downloadFile(`${base}/form16/${employeeId}`, { financialYear }, 'form16.pdf'),
  tdsStatement: async (employeeId: string, financialYear: number) =>
    unwrap(await api.get<ApiResponse<TdsStatement>>(`${base}/tds-statement/${employeeId}`, { params: { financialYear } })),
  myTdsStatement: async (financialYear: number) =>
    unwrap(await api.get<ApiResponse<TdsStatement>>(`${base}/tds-statement/mine`, { params: { financialYear } })),

  gratuity: async (asOf: string) =>
    unwrap(await api.get<ApiResponse<GratuityReport>>(`${base}/gratuity`, { params: { asOf } })),
  bonus: async (financialYear: number, rate: number) =>
    unwrap(await api.get<ApiResponse<BonusReport>>(`${base}/bonus`, { params: { financialYear, rate } })),

  saveStatutoryIds: async (employeeId: string, input: StatutoryIdsInput) =>
    unwrap(await api.put<ApiResponse<boolean>>(`/api/v1/employees/${employeeId}/statutory-ids`, { employeeId, ...input }, silent)),
};
