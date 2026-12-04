import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { NotificationPage, NotificationQuery } from '../types';

const base = '/api/v1/notifications';

/** The signed-in user's notifications. */
export const notificationsService = {
  list: async (q: NotificationQuery) => unwrap(await api.get<ApiResponse<NotificationPage>>(base, { params: q })),
  // Polled in the background: a failure is not shown as a toast.
  unreadCount: async () => unwrap(await api.get<ApiResponse<{ unreadCount: number }>>(`${base}/unread-count`, { silent: true })).unreadCount,
  markRead: async (id: number) => unwrap(await api.patch<ApiResponse<boolean>>(`${base}/${id}/read`)),
  markAllRead: async () => unwrap(await api.patch<ApiResponse<boolean>>(`${base}/read-all`)),
};
