import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { PushConfig, PushDevice } from '../types';

const base = '/api/v1/notifications/push';

/** The signed-in person's push notification devices. */
export const pushService = {
  config: async () => unwrap(await api.get<ApiResponse<PushConfig>>(`${base}/config`)),
  devices: async () => unwrap(await api.get<ApiResponse<PushDevice[]>>(`${base}/devices`)),
  subscribe: async (body: { endpoint: string; p256dh: string; auth: string; label: string }) =>
    api.post<ApiResponse<PushDevice>>(`${base}/devices`, body).then((r) => r.data),
  remove: async (id: number) => api.delete<ApiResponse<boolean>>(`${base}/devices/${id}`).then((r) => r.data),
  unsubscribe: async (endpoint: string) => api.post<ApiResponse<boolean>>(`${base}/unsubscribe`, { endpoint }).then((r) => r.data),
  test: async () => api.post<ApiResponse<number>>(`${base}/test`, {}).then((r) => r.data),
};
