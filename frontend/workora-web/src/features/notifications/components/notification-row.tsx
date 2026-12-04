'use client';

import Link from 'next/link';
import { AlertOctagon, AlertTriangle, CheckCircle2, Info } from 'lucide-react';
import { forwardRef, type HTMLAttributes, type MouseEvent, type Ref } from 'react';
import { cn } from '@workora/shared/lib/utils';
import { safeLink, timeAgo } from '../format';
import { NotificationType, type NotificationItem } from '../types';

const icons = {
  [NotificationType.Info]: { Icon: Info, className: 'text-sky-600 dark:text-sky-400' },
  [NotificationType.Warning]: { Icon: AlertTriangle, className: 'text-amber-600 dark:text-amber-400' },
  [NotificationType.Success]: { Icon: CheckCircle2, className: 'text-emerald-600 dark:text-emerald-400' },
  [NotificationType.Alert]: { Icon: AlertOctagon, className: 'text-red-600 dark:text-red-400' },
};

type RowProps = { item: NotificationItem; onOpen: (item: NotificationItem) => void; compact?: boolean } & Omit<HTMLAttributes<HTMLElement>, 'onClick'> & {
  onClick?: (e: MouseEvent<HTMLElement>) => void;
};

/**
 * One notification: a link when it leads somewhere, otherwise a button. Opening it marks it read.
 * It forwards its ref and props so a menu item can wrap it.
 */
export const NotificationRow = forwardRef<HTMLElement, RowProps>(function NotificationRow({ item, onOpen, compact, className, onClick, ...rest }, ref) {
  const { Icon, className: tone } = icons[item.type] ?? icons[NotificationType.Info];
  const href = safeLink(item.actionUrl);
  const body = (
    <>
      <Icon className={cn('mt-0.5 h-4 w-4 shrink-0', tone)} aria-hidden />
      <span className="min-w-0 flex-1">
        <span className={cn('block text-sm', item.isRead ? 'text-slate-700 dark:text-slate-300' : 'font-semibold text-slate-900 dark:text-slate-100')}>{item.title}</span>
        <span className={cn('block text-sm text-slate-600 dark:text-slate-400', compact && 'line-clamp-2')}>{item.message}</span>
        <span className="mt-0.5 block text-xs text-slate-400">{timeAgo(item.createdAt)}</span>
      </span>
      {!item.isRead && <span className="mt-1.5 h-2 w-2 shrink-0 rounded-full bg-brand-600" role="img" aria-label="Unread" />}
    </>
  );
  const rowClass = cn('flex w-full items-start gap-3 rounded-md px-3 py-2.5 text-left outline-none hover:bg-slate-50 focus-visible:ring-2 focus-visible:ring-brand-500 data-[highlighted]:bg-slate-100 dark:hover:bg-slate-800/60 dark:data-[highlighted]:bg-slate-800',
    !item.isRead && 'bg-brand-50/50 dark:bg-brand-950/30', className);
  const handleClick = (e: MouseEvent<HTMLElement>) => { onClick?.(e); onOpen(item); };
  return href
    ? <Link ref={ref as Ref<HTMLAnchorElement>} href={href} className={rowClass} onClick={handleClick} {...rest}>{body}</Link>
    : <button ref={ref as Ref<HTMLButtonElement>} type="button" className={rowClass} onClick={handleClick} {...rest}>{body}</button>;
});
