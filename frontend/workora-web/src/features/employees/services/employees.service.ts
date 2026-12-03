import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { CreateEmployeeInput, Employee, EmployeeDetail, EmployeeQuery, Lookup } from '../types';

type Raw = { id: number; uuid: string; name?: string; title?: string; departmentId?: number };
const toLookup = (r: Raw): Lookup => ({ id: r.id, uuid: r.uuid, name: r.name ?? r.title ?? '', departmentId: r.departmentId });

export const employeesService = {
  list: async (q: EmployeeQuery) => unwrap(await api.get<ApiResponse<PagedResult<Employee>>>('/api/v1/employees', { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<EmployeeDetail>>(`/api/v1/employees/${id}`)),
  create: async (input: CreateEmployeeInput) => unwrap(await api.post<ApiResponse<Employee>>('/api/v1/employees', input, { silent: true })),
  lookup: async (kind: 'departments' | 'designations' | 'branches') => {
    const page = unwrap(await api.get<ApiResponse<PagedResult<Raw>>>(`/api/v1/${kind}`, { params: { pageSize: 100 } }));
    return page.items.map(toLookup);
  },
};
