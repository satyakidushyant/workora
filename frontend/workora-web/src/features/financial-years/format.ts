import { format, parseISO } from 'date-fns';
import { FinancialYearMessages as Msg } from './messages';
import type { FinancialYear } from './types';

/** "Apr 2026 – Mar 2027". */
export function spanText(y: Pick<FinancialYear, 'startDate' | 'endDate'>): string {
  return `${format(parseISO(y.startDate), 'MMM yyyy')} – ${format(parseISO(y.endDate), 'MMM yyyy')}`;
}

/** Whole months from the 1st of the start month to the end of the end month; 0 when the dates are not whole months. */
export function monthsBetween(start: string, end: string): number {
  const s = parseISO(start);
  const e = parseISO(end);
  return (e.getFullYear() - s.getFullYear()) * 12 + e.getMonth() - s.getMonth() + 1;
}

const lastDay = (d: Date) => new Date(d.getFullYear(), d.getMonth() + 1, 0).getDate();

/** The problem with a start and end date, or null — the same rules the API checks. */
export function datesProblem(start: string, end: string): { field: 'startDate' | 'endDate'; message: string } | null {
  const s = parseISO(start);
  const e = parseISO(end);
  if (s.getDate() !== 1) return { field: 'startDate', message: Msg.StartFirst };
  if (e.getDate() !== lastDay(e)) return { field: 'endDate', message: Msg.EndLast };
  if (end <= start) return { field: 'endDate', message: Msg.EndAfterStart };
  if (monthsBetween(start, end) > 15) return { field: 'endDate', message: Msg.TooLong };
  return null;
}

/** Newest first, as the list shows them. */
export function newestFirst(items: FinancialYear[]): FinancialYear[] {
  return [...items].sort((a, b) => b.startDate.localeCompare(a.startDate));
}
