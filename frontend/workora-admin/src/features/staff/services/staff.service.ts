import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { InviteStaffInput, PlatformRole, StaffQuery, StaffUser } from '../types';

const base = '/api/v1/superadmin/users';

/** Returns the account and the server's message. Silent: the page shows the toast. */
const done = (res: { data: ApiResponse<StaffUser>; status: number }) => ({ user: unwrap(res), message: res.data.message });

/** Workora staff accounts (FR-04.9); SuperAdmins only. */
export const staffService = {
  list: async (q: StaffQuery) => unwrap(await api.get<ApiResponse<StaffUser[]>>(base, { params: q })),
  invite: async (input: InviteStaffInput) => done(await api.post<ApiResponse<StaffUser>>(base, input, { silent: true })),
  changeRole: async (uuid: string, role: PlatformRole) => done(await api.put<ApiResponse<StaffUser>>(`${base}/${uuid}/role`, { role }, { silent: true })),
  deactivate: async (uuid: string) => done(await api.patch<ApiResponse<StaffUser>>(`${base}/${uuid}/deactivate`, undefined, { silent: true })),
  activate: async (uuid: string) => done(await api.patch<ApiResponse<StaffUser>>(`${base}/${uuid}/activate`, undefined, { silent: true })),
  resendInvitation: async (uuid: string) => done(await api.post<ApiResponse<StaffUser>>(`${base}/${uuid}/invitation`, undefined, { silent: true })),
};
