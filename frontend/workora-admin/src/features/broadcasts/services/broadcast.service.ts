import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { Broadcast, BroadcastAudience, SendBroadcastInput } from '../types';

const base = '/api/v1/superadmin/broadcasts';

/** Notices to TenantAdmins (FR-37.5). */
export const broadcastService = {
  list: async (pageNumber: number, pageSize: number) =>
    unwrap(await api.get<ApiResponse<PagedResult<Broadcast>>>(base, { params: { pageNumber, pageSize } })),
  /** Silent: the page shows the count, or nothing while the choice is incomplete. */
  audience: async (allOrganizations: boolean, organizationUuids: string[]) =>
    unwrap(await api.post<ApiResponse<BroadcastAudience>>(`${base}/audience`, { allOrganizations, organizationUuids }, { silent: true })),
  send: async (input: SendBroadcastInput) => {
    const res = await api.post<ApiResponse<Broadcast>>(base, input, { silent: true });
    return { broadcast: unwrap(res), message: res.data.message };
  },
};
