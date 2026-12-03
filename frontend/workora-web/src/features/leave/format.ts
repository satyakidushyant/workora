import { format, parseISO } from 'date-fns';
import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { daysBetween } from '@/lib/dates';
import type { LeaveStatusCode } from './types';

/** "1 day", "0.5 day", "2.5 days". */
export function formatDays(n: number): string {
  const text = Number.isInteger(n) ? String(n) : n.toFixed(1).replace(/\.0$/, '');
  return `${text} ${n === 1 || n === 0.5 ? 'day' : 'days'}`;
}

/** "07 Dec 2026", "07 – 09 Dec 2026", "30 Nov – 02 Dec 2026". */
export function formatLeaveRange(start: string, end: string): string {
  const s = parseISO(start);
  const e = parseISO(end);
  if (start === end) return format(s, 'dd MMM yyyy');
  if (start.slice(0, 7) === end.slice(0, 7)) return `${format(s, 'dd')} – ${format(e, 'dd MMM yyyy')}`;
  if (start.slice(0, 4) === end.slice(0, 4)) return `${format(s, 'dd MMM')} – ${format(e, 'dd MMM yyyy')}`;
  return `${format(s, 'dd MMM yyyy')} – ${format(e, 'dd MMM yyyy')}`;
}

/** Calendar days in a range before weekly offs and holidays are taken off (the server makes the final count). */
export function estimateDays(start: string, end: string, halfDay: boolean): number {
  if (!start || !end || end < start) return 0;
  if (halfDay) return start === end ? 0.5 : 0;
  return daysBetween(start, end).length;
}

export function leaveTone(status: LeaveStatusCode): BadgeTone {
  switch (status) {
    case 3: return 'success';
    case 4: return 'danger';
    case 5: return 'neutral';
    default: return 'warning';
  }
}
