import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { ModulePermissions, Role, RoleDetail } from '../types';

const base = '/api/v1/roles';

export const rolesService = {
  /** Every role of the organization (system roles plus its own); roles are few, so one page of 100. */
  list: async () => unwrap(await api.get<ApiResponse<PagedResult<Role>>>(base, { params: { pageSize: 100 } })).items,
  get: async (id: number) => unwrap(await api.get<ApiResponse<RoleDetail>>(`${base}/${id}`)),
  create: async (body: { name: string; description?: string; permissionIds?: number[] }) =>
    unwrap(await api.post<ApiResponse<Role>>(base, body, { silent: true })),
  update: async (id: number, body: { name: string; description?: string | null }) =>
    unwrap(await api.put<ApiResponse<Role>>(`${base}/${id}`, { id, ...body }, { silent: true })),
  setPermissions: async (id: number, permissionIds: number[]) =>
    unwrap(await api.put<ApiResponse<boolean>>(`${base}/${id}/permissions`, { roleId: id, permissionIds }, { silent: true })),
  clone: async (id: number, newName: string, description?: string) =>
    unwrap(await api.post<ApiResponse<Role>>(`${base}/${id}/clone`, { sourceRoleId: id, newName, description }, { silent: true })),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${id}`, { silent: true })),
  permissions: async () => unwrap(await api.get<ApiResponse<ModulePermissions[]>>('/api/v1/permissions')),
};
