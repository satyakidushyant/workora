import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { OnboardingItem, OnboardingOwnerCode, OnboardingStatusCode } from './types';

export function statusTone(status: OnboardingStatusCode): BadgeTone {
  return status === 1 ? 'info' : status === 2 ? 'success' : 'neutral';
}

/** Item badge: late items show as danger, documents waiting for a check as warning. */
export function itemTone(item: Pick<OnboardingItem, 'status' | 'isOverdue'>): BadgeTone {
  if (item.status === 3) return 'success';
  if (item.status === 4) return 'neutral';
  if (item.isOverdue) return 'danger';
  return item.status === 2 ? 'warning' : 'info';
}

/** Share of items done or waived, 0–100. */
export function percent(done: number, total: number): number {
  return total === 0 ? 0 : Math.round((done / total) * 100);
}

const day = (iso: string) => Date.UTC(Number(iso.slice(0, 4)), Number(iso.slice(5, 7)) - 1, Number(iso.slice(8, 10)));

/** "Due today", "Due tomorrow", "Due in 3 days", "1 day late", "4 days late". Dates are yyyy-mm-dd. */
export function dueLabel(dueDate: string, today: string): string {
  const diff = Math.round((day(dueDate) - day(today)) / 86_400_000);
  if (diff === 0) return 'Due today';
  if (diff === 1) return 'Due tomorrow';
  if (diff > 1) return `Due in ${diff} days`;
  return diff === -1 ? '1 day late' : `${-diff} days late`;
}

/** Checklist due day in words: "On joining day", "2 days after joining", "1 day before joining". */
export function dueDaysLabel(days: number): string {
  if (days === 0) return 'On joining day';
  const n = Math.abs(days);
  return `${n} ${n === 1 ? 'day' : 'days'} ${days > 0 ? 'after' : 'before'} joining`;
}

/** Owner groups in a fixed order (employee first: that is what the joiner looks for), empty groups left out. */
export function groupByOwner<T extends { owner: OnboardingOwnerCode }>(items: T[]): { owner: OnboardingOwnerCode; items: T[] }[] {
  const order: OnboardingOwnerCode[] = [5, 1, 2, 3, 4];
  return order.map((owner) => ({ owner, items: items.filter((i) => i.owner === owner) })).filter((g) => g.items.length > 0);
}

/** Today in India as yyyy-mm-dd (business dates are Indian time). */
export function todayIst(now: number = Date.now()): string {
  return new Date(now + 5.5 * 3_600_000).toISOString().slice(0, 10);
}

/** What the joiner sees under a document item. */
export function documentHint(item: Pick<OnboardingItem, 'status' | 'note'>): string | null {
  if (item.status === 2) return 'Handed in. HR will check it.';
  if (item.status === 1 && item.note) return `Sent back: ${item.note}. Hand in a new one.`;
  return null;
}
