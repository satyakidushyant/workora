'use client';

import * as Menu from '@radix-ui/react-dropdown-menu';
import Link from 'next/link';
import { Bell } from 'lucide-react';
import { useState } from 'react';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { badgeText } from '../format';
import { useNotificationActions, useNotifications, useUnreadNotificationCount } from '../hooks/useNotifications';
import { NotificationMessages as Msg } from '../messages';
import type { NotificationItem } from '../types';
import { NotificationRow } from './notification-row';

const Latest = { pageSize: 8 };

/** Bell in the top bar: the unread count, and the latest notifications when opened. */
export function NotificationBell() {
  const [open, setOpen] = useState(false);
  const { data: unread = 0 } = useUnreadNotificationCount();
  const { data, isLoading, error } = useNotifications(open ? Latest : null);
  const { markRead, markAllRead } = useNotificationActions();
  const badge = badgeText(unread);

  const openItem = (item: NotificationItem) => {
    if (!item.isRead) void markRead(item.id).catch(() => undefined);
  };

  return (
    <Menu.Root open={open} onOpenChange={setOpen}>
      <Menu.Trigger aria-label={badge ? Msg.OpenWithUnread(unread) : Msg.Open}
        className="relative flex h-9 w-9 items-center justify-center rounded-full text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800">
        <Bell className="h-5 w-5" />
        {badge && (
          <span className="absolute -right-0.5 -top-0.5 min-w-[1.125rem] rounded-full bg-red-600 px-1 text-center text-[10px] font-semibold leading-[1.125rem] text-white">{badge}</span>
        )}
      </Menu.Trigger>
      <Menu.Portal>
        <Menu.Content align="end" sideOffset={6} className="z-50 w-[22rem] max-w-[calc(100vw-1rem)] rounded-lg border border-slate-200 bg-white shadow-lg dark:border-slate-700 dark:bg-slate-900">
          <div className="flex items-center justify-between border-b border-slate-200 px-3 py-2 dark:border-slate-700">
            <p className="text-sm font-semibold text-slate-900 dark:text-slate-100">{Msg.Title}</p>
            {unread > 0 && (
              <Menu.Item className="cursor-pointer rounded px-1 text-xs font-medium text-brand-700 outline-none hover:underline data-[highlighted]:underline dark:text-brand-300"
                onSelect={(e) => { e.preventDefault(); void markAllRead().catch(() => undefined); }}>
                {Msg.MarkAllRead}
              </Menu.Item>
            )}
          </div>
          <div className="max-h-96 overflow-y-auto p-1">
            {error ? <p className="px-3 py-6 text-center text-sm text-slate-500">{Msg.LoadFailed}</p>
              : isLoading || !data ? <div className="space-y-2 p-2"><Skeleton className="h-12" /><Skeleton className="h-12" /></div>
              : data.items.length === 0 ? <p className="px-3 py-6 text-center text-sm text-slate-500">{Msg.Empty}</p>
              : data.items.map((item) => (
                <Menu.Item key={item.id} asChild>
                  <NotificationRow item={item} onOpen={openItem} compact />
                </Menu.Item>
              ))}
          </div>
          <div className="border-t border-slate-200 p-1 dark:border-slate-700">
            <Menu.Item asChild>
              <Link href="/app/notifications" className="block rounded-md px-3 py-2 text-center text-sm font-medium text-brand-700 outline-none data-[highlighted]:bg-slate-100 dark:text-brand-300 dark:data-[highlighted]:bg-slate-800">
                {Msg.SeeAll}
              </Link>
            </Menu.Item>
          </div>
        </Menu.Content>
      </Menu.Portal>
    </Menu.Root>
  );
}
