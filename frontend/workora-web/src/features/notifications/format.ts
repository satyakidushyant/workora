import { formatDate } from '@workora/shared/lib/utils';
import { NotificationMessages as Msg } from './messages';

/** "5 min ago", "3 hours ago", "yesterday", then the date after a week. */
export function timeAgo(iso: string, now: Date = new Date()): string {
  const minutes = Math.floor((now.getTime() - new Date(iso).getTime()) / 60_000);
  if (minutes < 1) return Msg.JustNow;
  if (minutes < 60) return Msg.MinutesAgo(minutes);
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return Msg.HoursAgo(hours);
  const days = Math.floor(hours / 24);
  if (days < 7) return Msg.DaysAgo(days);
  return formatDate(iso);
}

/** Only links inside the portal are followed; anything else is ignored. */
export function safeLink(url: string | null | undefined): string | null {
  return url && /^\/app(\/|$)/.test(url) && !url.startsWith('//') ? url : null;
}

/** Badge text for the bell: nothing at zero, 99+ above 99. */
export function badgeText(unread: number): string | null {
  if (unread <= 0) return null;
  return unread > 99 ? '99+' : String(unread);
}
