import { format, parseISO } from 'date-fns';
import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { daysBetween } from '@/lib/dates';
import type { EncashmentAction, EncashmentStatusCode, LeaveAccrualMethodCode, LeaveAccrualResult, LeaveEncashment, LeaveStatusCode } from './types';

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

/** "Yearly", "Monthly · carries up to 5 days". */
export function creditText(method: LeaveAccrualMethodCode, carryForwardLimit: number): string {
  const credit = method === 2 ? 'Monthly' : 'Yearly';
  return carryForwardLimit > 0 ? `${credit} · carries up to ${formatDays(carryForwardLimit)}` : credit;
}

/** "Up to 10 days a year, keeping 5" for an encashable type; null when it is not. */
export function encashText(t: { isEncashable: boolean; encashMaxDaysPerYear: number; encashMinBalance: number }): string | null {
  if (!t.isEncashable) return null;
  const keep = t.encashMinBalance > 0 ? `, keeping ${formatDays(t.encashMinBalance)}` : '';
  return `Encash up to ${formatDays(t.encashMaxDaysPerYear)} a year${keep}`;
}

/** Badge text and tone of an encashment; an approved one shows "Paid" once payroll paid it. */
export function encashmentState(e: Pick<LeaveEncashment, 'status' | 'paidAmount'>): { label: string; tone: BadgeTone } {
  const s: EncashmentStatusCode = e.status;
  if (s === 2) return e.paidAmount != null ? { label: 'Paid', tone: 'success' } : { label: 'Approved, to be paid', tone: 'info' };
  if (s === 1) return { label: 'Waiting for HR', tone: 'warning' };
  return s === 3 ? { label: 'Rejected', tone: 'danger' } : { label: 'Withdrawn', tone: 'neutral' };
}

/** The actions the viewer has on an encashment, in button order. */
export function encashmentActions(e: Pick<LeaveEncashment, 'canApprove' | 'canReject' | 'canCancel'>): EncashmentAction[] {
  return [...(e.canCancel ? ['cancel' as const] : []), ...(e.canReject ? ['reject' as const] : []), ...(e.canApprove ? ['approve' as const] : [])];
}

/** What an accrual run did, in a sentence. */
export function accrualSummary(r: LeaveAccrualResult): string {
  if (r.balancesCredited === 0 && r.balancesCarried === 0) return 'Everything was already credited; nothing changed.';
  const parts: string[] = [];
  if (r.balancesCredited) parts.push(`${formatDays(r.daysCredited)} credited to ${r.balancesCredited} balance${r.balancesCredited === 1 ? '' : 's'}`);
  if (r.balancesCarried) parts.push(`${formatDays(r.daysCarried)} carried into ${r.year} for ${r.balancesCarried} balance${r.balancesCarried === 1 ? '' : 's'}`);
  return `${parts.join('; ')}.`;
}

/** The leave year a day (yyyy-MM-dd) falls in, named by the year it starts in. */
export function leaveYearOf(day: string, startMonth: number): number {
  const year = Number(day.slice(0, 4));
  return Number(day.slice(5, 7)) >= startMonth ? year : year - 1;
}

/** "2026", or "2026-27" when leave years do not start in January. */
export function leaveYearName(year: number, startMonth: number): string {
  return startMonth <= 1 ? String(year) : `${year}-${String((year + 1) % 100).padStart(2, '0')}`;
}

/** Last, this and next leave year, for a year picker. */
export function leaveYearChoices(today: string, startMonth: number): { value: number; label: string }[] {
  const current = leaveYearOf(today, startMonth);
  return [current - 1, current, current + 1].map((y) => ({ value: y, label: leaveYearName(y, startMonth) }));
}
