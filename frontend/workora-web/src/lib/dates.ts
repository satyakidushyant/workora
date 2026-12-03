import { addDays, format, parseISO } from 'date-fns';

/** Today's date in the browser's time zone as "yyyy-MM-dd" (not UTC, which can be a different day). */
export function localToday(): string {
  return format(new Date(), 'yyyy-MM-dd');
}

/** "yyyy-MM-dd" shifted by whole days. */
export function shiftDate(date: string, days: number): string {
  return format(addDays(parseISO(date), days), 'yyyy-MM-dd');
}

/** "yyyy-MM" of today. */
export function currentMonth(): string {
  return format(new Date(), 'yyyy-MM');
}

/** Year, month and first/last day of a "yyyy-MM" value. */
export function monthRange(value: string): { year: number; month: number; start: string; end: string } {
  const [y, m] = value.split('-').map(Number) as [number, number];
  const last = new Date(y, m, 0).getDate();
  const mm = String(m).padStart(2, '0');
  return { year: y, month: m, start: `${y}-${mm}-01`, end: `${y}-${mm}-${String(last).padStart(2, '0')}` };
}

/** Every "yyyy-MM-dd" from start to end inclusive. */
export function daysBetween(start: string, end: string): string[] {
  const out: string[] = [];
  for (let d = start; d <= end; d = shiftDate(d, 1)) out.push(d);
  return out;
}
