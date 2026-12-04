import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { notificationsService as svc } from '../services/notifications.service';
import type { NotificationQuery } from '../types';

/** Unread count for the bell, checked every minute. */
export function useUnreadNotificationCount() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.notificationCount(company), svc.unreadCount, { refreshInterval: 60_000 });
}

/** A page of notifications; pass null to wait (the bell loads its list only when opened). */
export function useNotifications(q: NotificationQuery | null) {
  const company = useActiveCompanyUuid();
  return useSWR(q ? keys.notifications(company, q) : null, () => svc.list(q!));
}

/** Marking read; refreshes the bell and every list. */
export function useNotificationActions() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  const refresh = () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('notif'));
  return {
    markRead: async (id: number) => { await svc.markRead(id); await refresh(); },
    markAllRead: async () => { await svc.markAllRead(); await refresh(); },
  };
}
