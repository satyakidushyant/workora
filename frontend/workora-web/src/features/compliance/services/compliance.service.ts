import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type {
  BonusReport, DeclarationInput, DeclarationQuery, GratuityReport, MyTaxDeclaration, ReturnKind, StatutoryFile, StatutoryIdsInput, StatutoryReport, TaxDeclaration, TdsStatement,
} from '../types';

const base = '/api/v1/compliance';
const silent = { silent: true };
const returnPath: Record<ReturnKind, string> = { ecr: 'epf/ecr', esic: 'esic/monthly-return', pt: 'pt/return' };

/** Statutory returns, investment declarations and TDS statements of the active company. */
export const complianceService = {
  report: async (month: number, year: number) =>
    unwrap(await api.get<ApiResponse<StatutoryReport>>(`${base}/summary`, { params: { month, year } })),
  returnFile: async (kind: ReturnKind, month: number, year: number) =>
    unwrap(await api.get<ApiResponse<StatutoryFile>>(`${base}/${returnPath[kind]}`, { params: { month, year }, ...silent })),

  declarations: async (q: DeclarationQuery) =>
    unwrap(await api.get<ApiResponse<PagedResult<TaxDeclaration>>>(`${base}/declarations`, { params: q })),
  verify: async (id: number, comments: string | null) =>
    unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/verify`, { comments }, silent)),
  reject: async (id: number, comments: string) =>
    unwrap(await api.post<ApiResponse<TaxDeclaration>>(`${base}/declarations/${id}/reject`, { comments }, silent)),

  myDeclaration: async (financialYear: number) =>
    unwrap(await api.get<ApiResponse<MyTaxDeclaration>>(`${base}/declarations/mine`, { params: { financialYear } })),
  submitMyDeclaration: async (input: DeclarationInput) =>
    unwrap(await api.put<ApiResponse<TaxDeclaration>>(`${base}/declarations/mine`, input, silent)),

  tdsStatement: async (employeeId: number, financialYear: number) =>
    unwrap(await api.get<ApiResponse<TdsStatement>>(`${base}/tds-statement/${employeeId}`, { params: { financialYear } })),
  myTdsStatement: async (financialYear: number) =>
    unwrap(await api.get<ApiResponse<TdsStatement>>(`${base}/tds-statement/mine`, { params: { financialYear } })),

  gratuity: async (asOf: string) =>
    unwrap(await api.get<ApiResponse<GratuityReport>>(`${base}/gratuity`, { params: { asOf } })),
  bonus: async (financialYear: number, rate: number) =>
    unwrap(await api.get<ApiResponse<BonusReport>>(`${base}/bonus`, { params: { financialYear, rate } })),

  saveStatutoryIds: async (employeeId: number, input: StatutoryIdsInput) =>
    unwrap(await api.put<ApiResponse<boolean>>(`/api/v1/employees/${employeeId}/statutory-ids`, { employeeId, ...input }, silent)),
};
