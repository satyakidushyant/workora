import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type {
  BankDetailInput, CreateEmployeeInput, EmergencyContactInput, Employee, EmployeeDetail, EmployeeQuery, Lookup, PlacementInput, UpdateEmployeeInput,
} from '../types';

type Raw = { id: number; uuid: string; name?: string; title?: string; departmentId?: number };
const toLookup = (r: Raw): Lookup => ({ id: r.id, uuid: r.uuid, name: r.name ?? r.title ?? '', departmentId: r.departmentId });
const base = '/api/v1/employees';
const silent = { silent: true };

export const employeesService = {
  list: async (q: EmployeeQuery) => unwrap(await api.get<ApiResponse<PagedResult<Employee>>>(base, { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<EmployeeDetail>>(`${base}/${id}`)),
  directReports: async (id: number) => unwrap(await api.get<ApiResponse<Employee[]>>(`${base}/${id}/direct-reports`)),
  create: async (input: CreateEmployeeInput) => unwrap(await api.post<ApiResponse<Employee>>(base, input, silent)),
  update: async (id: number, input: UpdateEmployeeInput) => unwrap(await api.put<ApiResponse<Employee>>(`${base}/${id}`, { id, ...input }, silent)),
  transfer: async (id: number, input: PlacementInput) => unwrap(await api.patch<ApiResponse<Employee>>(`${base}/${id}/transfer`, { id, ...input }, silent)),
  promote: async (id: number, newDesignationId: number, remarks?: string | null) =>
    unwrap(await api.patch<ApiResponse<Employee>>(`${base}/${id}/promote`, { id, newDesignationId, remarks: remarks || null }, silent)),
  terminate: async (id: number, terminationDate: string, reason?: string | null) =>
    unwrap(await api.patch<ApiResponse<boolean>>(`${base}/${id}/terminate`, { id, terminationDate, reason: reason || null }, silent)),
  reactivate: async (id: number, input: PlacementInput) => unwrap(await api.patch<ApiResponse<Employee>>(`${base}/${id}/reactivate`, { id, ...input }, silent)),
  saveEmergencyContact: async (employeeId: number, input: EmergencyContactInput) =>
    unwrap(await api.post<ApiResponse<boolean>>(`${base}/${employeeId}/emergency-contacts`, { employeeId, ...input }, silent)),
  saveBankDetails: async (employeeId: number, input: BankDetailInput) =>
    unwrap(await api.put<ApiResponse<boolean>>(`${base}/${employeeId}/bank-details`, { employeeId, ...input }, silent)),
  lookup: async (kind: 'departments' | 'designations' | 'branches') => {
    const page = unwrap(await api.get<ApiResponse<PagedResult<Raw>>>(`/api/v1/${kind}`, { params: { pageSize: 100 } }));
    return page.items.map(toLookup);
  },
};
