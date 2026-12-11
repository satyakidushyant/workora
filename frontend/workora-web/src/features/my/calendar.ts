/** My attendance as a month calendar (FR-17): the server decides each day's status; this file only lays it out. */

export type CalendarStatus = 'present' | 'halfDay' | 'absent' | 'leave' | 'holiday' | 'weeklyOff' | 'field' | 'none';

export interface CalendarDay {
  date: string;
  status: CalendarStatus;
  checkIn?: string | null;
  checkOut?: string | null;
  workedMinutes?: number | null;
  isLate: boolean;
  holidayName?: string | null;
  leaveTypeName?: string | null;
  isToday: boolean;
  isFuture: boolean;
}

export interface CalendarTotals {
  present: number; late: number; halfDay: number; absent: number; leave: number; field: number; holiday: number; weeklyOff: number;
}

export interface MyAttendanceCalendar { year: number; month: number; totals: CalendarTotals; days: CalendarDay[] }

/** "2026-12" moved by whole months. */
export function addMonths(value: string, months: number): string {
  const [y, m] = value.split('-').map(Number) as [number, number];
  const d = new Date(y, m - 1 + months, 1);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
}

/** "December 2026". */
export function monthTitle(value: string): string {
  const [y, m] = value.split('-').map(Number) as [number, number];
  return new Date(y, m - 1, 1).toLocaleDateString('en-GB', { month: 'long', year: 'numeric' });
}

/** The month's days in Monday-first weeks; null cells pad the first and last week. */
export function calendarWeeks(year: number, month: number, days: CalendarDay[]): (CalendarDay | null)[][] {
  const first = new Date(year, month - 1, 1).getDay(); // 0 = Sunday
  const lead = (first + 6) % 7;
  const cells: (CalendarDay | null)[] = [...Array<null>(lead).fill(null), ...days];
  while (cells.length % 7) cells.push(null);
  const weeks: (CalendarDay | null)[][] = [];
  for (let i = 0; i < cells.length; i += 7) weeks.push(cells.slice(i, i + 7));
  return weeks;
}

export const STATUS_LABEL: Record<CalendarStatus, string> = {
  present: 'Present', halfDay: 'Half day', absent: 'Absent', leave: 'On leave', holiday: 'Holiday', weeklyOff: 'Weekly off', field: 'Field visit', none: '',
};

/** Tinted cell and label colours per status, light and dark. Literal strings so Tailwind keeps them. */
export const STATUS_STYLE: Record<CalendarStatus, { cell: string; text: string; dot: string }> = {
  present: { cell: 'bg-emerald-500/[0.07] dark:bg-emerald-400/[0.08]', text: 'text-emerald-700 dark:text-emerald-300', dot: 'bg-emerald-500' },
  halfDay: { cell: 'bg-violet-500/[0.07] dark:bg-violet-400/[0.08]', text: 'text-violet-700 dark:text-violet-300', dot: 'bg-violet-500' },
  absent: { cell: 'bg-red-500/[0.07] dark:bg-red-400/[0.08]', text: 'text-red-700 dark:text-red-300', dot: 'bg-red-500' },
  leave: { cell: 'bg-sky-500/[0.08] dark:bg-sky-400/[0.08]', text: 'text-sky-700 dark:text-sky-300', dot: 'bg-sky-500' },
  holiday: { cell: 'bg-pink-500/[0.07] dark:bg-pink-400/[0.08]', text: 'text-pink-700 dark:text-pink-300', dot: 'bg-pink-500' },
  weeklyOff: { cell: 'bg-slate-900/[0.03] dark:bg-white/[0.03]', text: 'text-slate-500 dark:text-slate-400', dot: 'bg-slate-400' },
  field: { cell: 'bg-orange-500/[0.07] dark:bg-orange-400/[0.08]', text: 'text-orange-700 dark:text-orange-300', dot: 'bg-orange-500' },
  none: { cell: '', text: 'text-slate-400', dot: 'bg-slate-300' },
};

/** The small line under a day's status: times, the holiday or the leave type. */
export function dayDetail(d: CalendarDay): string | null {
  if (d.status === 'holiday') return d.holidayName ?? null;
  if (d.status === 'leave') return d.leaveTypeName ?? null;
  if (d.checkIn) return d.checkOut ? `${d.checkIn} – ${d.checkOut}` : d.checkIn;
  return null;
}
