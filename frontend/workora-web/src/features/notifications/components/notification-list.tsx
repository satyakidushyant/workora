'use client';

import { useState } from 'react';
import { Bell } from 'lucide-react';
import { Button } from '@workora/shared/components/ui/button';
import { Card } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn } from '@workora/shared/lib/utils';
import { useNotificationActions, useNotifications } from '../hooks/useNotifications';
import { NotificationMessages as Msg } from '../messages';
import type { NotificationItem } from '../types';
import { NotificationRow } from './notification-row';

const PageSize = 20;

/** All of the signed-in user's notifications, or only the unread ones, a page at a time. */
export function NotificationList() {
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);
  const { data, error, isLoading, mutate } = useNotifications({ unreadOnly, pageNumber: page, pageSize: PageSize });
  const { markRead, markAllRead } = useNotificationActions();
  const [marking, setMarking] = useState(false);
  const pages = data ? Math.max(1, Math.ceil(data.totalCount / PageSize)) : 1;

  const show = (onlyUnread: boolean) => { setUnreadOnly(onlyUnread); setPage(1); };
  const openItem = (item: NotificationItem) => { if (!item.isRead) void markRead(item.id).catch(() => undefined); };
  const readAll = async () => {
    setMarking(true);
    try { await markAllRead(); } catch { /* the error toast is shown by the API client */ } finally { setMarking(false); }
  };

  const tab = (active: boolean) => cn('rounded-md px-3 py-1.5 text-sm font-medium',
    active ? 'bg-white text-slate-900 shadow-sm dark:bg-slate-800 dark:text-slate-100' : 'text-slate-600 hover:text-slate-900 dark:text-slate-400');

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div role="group" aria-label={Msg.Title} className="inline-flex rounded-lg bg-slate-100 p-1 dark:bg-slate-900">
          <button type="button" className={tab(!unreadOnly)} aria-pressed={!unreadOnly} onClick={() => show(false)}>{Msg.All}</button>
          <button type="button" className={tab(unreadOnly)} aria-pressed={unreadOnly} onClick={() => show(true)}>
            {Msg.Unread}{data && data.unreadCount > 0 ? ` (${data.unreadCount})` : ''}
          </button>
        </div>
        <Button variant="secondary" size="sm" onClick={readAll} loading={marking} disabled={!data || data.unreadCount === 0}>{Msg.MarkAllRead}</Button>
      </div>

      {error ? <ErrorState message={ApiError.from(error).message || Msg.LoadFailed} onRetry={() => mutate()} />
        : isLoading || !data ? <Skeleton className="h-64" />
        : data.items.length === 0 ? (
          <Card><EmptyState icon={<Bell className="h-6 w-6" />} title={unreadOnly ? Msg.EmptyUnread : Msg.Empty} description={unreadOnly ? undefined : Msg.EmptyHint} /></Card>
        ) : (
          <Card className="divide-y divide-slate-100 p-1 dark:divide-slate-800">
            {data.items.map((item) => <NotificationRow key={item.id} item={item} onOpen={openItem} />)}
          </Card>
        )}

      {data && pages > 1 && (
        <div className="flex items-center justify-between text-sm text-slate-600 dark:text-slate-400">
          <span>{Msg.PageOf(page, pages)}</span>
          <div className="flex gap-2">
            <Button variant="secondary" size="sm" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>{Msg.Previous}</Button>
            <Button variant="secondary" size="sm" disabled={page >= pages} onClick={() => setPage((p) => p + 1)}>{Msg.Next}</Button>
          </div>
        </div>
      )}
    </div>
  );
}
