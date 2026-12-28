import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { CompanyMoveOptions, CompanyMoveResult, EmployeeRecord, MoveEmployeeInput } from '../types';

const base = (employeeId: string) => `/api/v1/employees/${employeeId}`;

/** Moving an employee to another company of the organization, and their records across companies. */
export const companyMovesService = {
  options: async (employeeId: string) => unwrap(await api.get<ApiResponse<CompanyMoveOptions>>(`${base(employeeId)}/move-options`)),
  move: async (employeeId: string, input: MoveEmployeeInput) =>
    unwrap(await api.post<ApiResponse<CompanyMoveResult>>(`${base(employeeId)}/move-company`, input)),
  records: async (employeeId: string) => unwrap(await api.get<ApiResponse<EmployeeRecord[]>>(`${base(employeeId)}/records`)),
};
