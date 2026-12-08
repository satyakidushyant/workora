import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { CreateUserInput, User, UserCompanyAccess, UserDetail, UserQuery } from '../types';

const base = '/api/v1/users';

export const usersService = {
  list: async (q: UserQuery) => unwrap(await api.get<ApiResponse<PagedResult<User>>>(base, { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<UserDetail>>(`${base}/${id}`)),
  create: async (input: CreateUserInput) => unwrap(await api.post<ApiResponse<User>>(base, input, { silent: true })),
  update: async (id: number, body: { firstName: string; lastName: string; employeeId?: number | null }) =>
    unwrap(await api.put<ApiResponse<User>>(`${base}/${id}`, body, { silent: true })),
  setActive: async (id: number, active: boolean) =>
    unwrap(await api.patch<ApiResponse<boolean>>(`${base}/${id}/${active ? 'activate' : 'deactivate'}`, undefined, { silent: true })),
  /** Unlocks an account locked after wrong passwords. */
  unlock: async (id: number) => unwrap(await api.patch<ApiResponse<boolean>>(`${base}/${id}/unlock`, undefined, { silent: true })),
  assignRoles: async (id: number, roleIds: number[]) =>
    unwrap(await api.post<ApiResponse<boolean>>(`${base}/${id}/roles`, { roleIds }, { silent: true })),
  companyAccess: async (id: number) => unwrap(await api.get<ApiResponse<UserCompanyAccess[]>>(`${base}/${id}/company-access`)),
  setCompanyAccess: async (id: number, companyUuids: string[], defaultCompanyUuid: string) =>
    unwrap(await api.put<ApiResponse<UserCompanyAccess[]>>(`${base}/${id}/company-access`, { companyUuids, defaultCompanyUuid }, { silent: true })),
  resetPassword: async (id: number, newPassword: string) =>
    unwrap(await api.post<ApiResponse<boolean>>(`${base}/${id}/reset-password`, { userId: id, newPassword }, { silent: true })),
};
