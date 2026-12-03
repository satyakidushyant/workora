import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { Ticket, TicketPriorityCode, TicketStatusCode } from './types';

export function statusTone(status: TicketStatusCode): BadgeTone {
  return status === 1 ? 'warning' : status === 2 || status === 3 ? 'info' : status === 4 ? 'success' : 'neutral';
}

export function priorityTone(priority: TicketPriorityCode): BadgeTone {
  return priority === 4 ? 'danger' : priority === 3 ? 'warning' : 'neutral';
}

/** Someone still has to act: waiting, assigned or in progress. */
export const isOpen = (t: Pick<Ticket, 'status'>) => t.status <= 3;

/** "Just now", "5 min ago", "3 h ago", "2 days ago", then the date. */
export function ago(iso: string, now: number = Date.now()): string {
  const min = Math.floor((now - Date.parse(iso)) / 60_000);
  if (min < 1) return 'Just now';
  if (min < 60) return `${min} min ago`;
  const h = Math.floor(min / 60);
  if (h < 24) return `${h} h ago`;
  const d = Math.floor(h / 24);
  if (d < 7) return d === 1 ? '1 day ago' : `${d} days ago`;
  return new Date(iso).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' });
}

/** What the employee is waiting for, in their words. */
export function nextStep(t: Pick<Ticket, 'status' | 'assigneeName'>): string {
  switch (t.status) {
    case 1: return 'Waiting for someone from the helpdesk to pick it up.';
    case 2: return `With ${t.assigneeName}, who has not started yet.`;
    case 3: return `${t.assigneeName} is working on it.`;
    case 4: return 'Resolved. Close it if the problem is gone, or reopen it.';
    default: return 'Closed.';
  }
}
