import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { Payhead, PayheadInput, PayheadList } from '../types';

const base = '/api/v1/payheads';

/** The active company's payheads. */
export const payheadsService = {
  list: async () => unwrap(await api.get<ApiResponse<PayheadList>>(base)),
  create: async (p: PayheadInput) => unwrap(await api.post<ApiResponse<Payhead>>(base, p)),
  update: async (id: number, p: PayheadInput) => unwrap(await api.put<ApiResponse<Payhead>>(`${base}/${id}`, p)),
  setActive: async (id: number, isActive: boolean) => unwrap(await api.patch<ApiResponse<Payhead>>(`${base}/${id}/active`, { isActive })),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${id}`)),
  addDefaults: async () => {
    const res = await api.post<ApiResponse<PayheadList>>(`${base}/defaults`);
    return { list: unwrap(res), message: res.data.message };
  },
};
