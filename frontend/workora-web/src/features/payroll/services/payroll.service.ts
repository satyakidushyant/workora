import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { AssignSalaryInput, DisbursementFile, OffCycleInput, PayrollCoverage, PayrollRun, PayrollRunDetail, PayrollRunQuery, Payslip, SalaryAssignment, SalaryComponentInput, SalaryPreview, SalaryStructure, SalaryStructureInput } from '../types';

const base = '/api/v1/payroll';
const silent = { silent: true };

/** Downloads a file and saves it under the name the server gives it; a JSON body is the server's reason it could not. */
async function saveFile(url: string, fallbackName: string) {
  const res = await api.get<Blob>(url, { responseType: 'blob', silent: true, timeout: 120_000 });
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

/** Payroll runs, salary structures and salaries of the active company. */
export const payrollService = {
  runs: async (q: PayrollRunQuery) => unwrap(await api.get<ApiResponse<PagedResult<PayrollRun>>>(`${base}/runs`, { params: q })),
  run: async (id: number) => unwrap(await api.get<ApiResponse<PayrollRunDetail>>(`${base}/runs/${id}`)),
  createRun: async (companyId: number, periodMonth: number, periodYear: number, branchId: number | null = null) =>
    unwrap(await api.post<ApiResponse<PayrollRunDetail>>(`${base}/runs`, { companyId, periodMonth, periodYear, branchId }, silent)),
  /** Which branches of a month already have a run (FR-28.1). */
  coverage: async (year: number, month: number) => unwrap(await api.get<ApiResponse<PayrollCoverage>>(`${base}/runs/coverage`, { params: { year, month } })),
  createOffCycle: async (input: OffCycleInput) => unwrap(await api.post<ApiResponse<PayrollRunDetail>>(`${base}/runs/off-cycle`, input, silent)),
  recalculate: async (id: number) => unwrap(await api.post<ApiResponse<PayrollRun>>(`${base}/runs/${id}/process`, undefined, silent)),
  approve: async (id: number) => unwrap(await api.post<ApiResponse<PayrollRun>>(`${base}/runs/${id}/approve`, undefined, silent)),
  disburse: async (id: number) => unwrap(await api.post<ApiResponse<PayrollRun>>(`${base}/runs/${id}/disburse`, undefined, silent)),
  cancel: async (id: number) => unwrap(await api.post<ApiResponse<PayrollRun>>(`${base}/runs/${id}/cancel`, undefined, silent)),
  disbursement: async (id: number) => unwrap(await api.get<ApiResponse<DisbursementFile>>(`${base}/runs/${id}/disbursement`, silent)),
  /** Every payslip of an approved or paid run as print-ready pages in a ZIP (FR-28.4). */
  payslipsZip: (id: number) => saveFile(`${base}/runs/${id}/payslips/zip`, `payslips-${id}.zip`),
  /** One employee's payslip of an approved or paid run as a PDF (FR-28.4). */
  payslipPdf: (runId: number, employeeId: number) => saveFile(`${base}/runs/${runId}/payslips/${employeeId}/pdf`, 'payslip.pdf'),

  structures: async () => unwrap(await api.get<ApiResponse<SalaryStructure[]>>(`${base}/structures`)),
  createStructure: async (companyId: number, input: SalaryStructureInput) =>
    unwrap(await api.post<ApiResponse<SalaryStructure>>(`${base}/structures`, { companyId, ...input }, silent)),
  updateStructure: async (id: number, input: SalaryStructureInput) =>
    unwrap(await api.put<ApiResponse<SalaryStructure>>(`${base}/structures/${id}`, { id, ...input }, silent)),

  /** Works the lines out for a monthly basic over a full month, formulas included. */
  previewStructure: async (monthlyBasic: number, components: SalaryComponentInput[]) =>
    unwrap(await api.post<ApiResponse<SalaryPreview>>(`${base}/structures/preview`, { monthlyBasic, components }, silent)),

  salaryHistory: async (employeeId: number) => unwrap(await api.get<ApiResponse<SalaryAssignment[]>>(`${base}/structures/history/${employeeId}`)),
  assignSalary: async (input: AssignSalaryInput) => unwrap(await api.post<ApiResponse<boolean>>(`${base}/assign-structure`, input, silent)),

  myPayslips: async (year: number) => unwrap(await api.get<ApiResponse<Payslip[]>>(`${base}/my-payslips`, { params: { year } })),
  /** One of the signed-in employee's own payslips as a PDF. */
  myPayslipPdf: (payslipId: number) => saveFile(`${base}/my-payslips/${payslipId}/pdf`, 'payslip.pdf'),
};
