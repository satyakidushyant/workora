import { addDays, format, parseISO } from 'date-fns';
import { AttendanceMessages } from './messages';
import type { Correction } from './types';

/** Whether a correction still waits for a decision: pending, or approved by the manager and waiting for HR. */
export function isOpenCorrection(c: Pick<Correction, 'status'>): boolean {
  return c.status === 1 || c.status === 4;
}

/** What approving does, for the decision dialog: HR's approval (or one waiting for HR) corrects the day; a manager's may go to HR first. */
export function approveEffect(c: Pick<Correction, 'status'>, isHr: boolean): string {
  return isHr || c.status === 4 ? AttendanceMessages.ApproveUpdates : AttendanceMessages.ApproveMayGoToHr;
}

/** "09:05" in the viewer's time zone, or "—". */
export function formatTime(value: string | null | undefined): string {
  if (!value) return '—';
  try {
    return format(parseISO(value), 'HH:mm');
  } catch {
    return '—';
  }
}

/** Check-out time, with "+1" when it falls on the day after the attendance date. */
export function formatCheckOut(value: string | null | undefined, attendanceDate: string): string {
  if (!value) return '—';
  const out = parseISO(value);
  return format(out, 'yyyy-MM-dd') > attendanceDate ? `${format(out, 'HH:mm')} +1` : format(out, 'HH:mm');
}

/** Decimal hours as "8 h 30 m"; empty for zero. */
export function formatHours(hours: number | null | undefined): string {
  if (!hours) return '—';
  const total = Math.round(hours * 60);
  const h = Math.floor(total / 60);
  const m = total % 60;
  if (!h) return `${m} m`;
  return m ? `${h} h ${m} m` : `${h} h`;
}

/**
 * The instant for a local date and "HH:mm" time, with the browser's offset, e.g. "2026-12-03T09:00:00+05:30".
 * `nextDay` moves it to the following day (a night shift's check-out).
 */
export function toInstant(date: string, time: string, nextDay = false): string {
  const [h = 0, m = 0] = time.split(':').map(Number);
  const base = parseISO(date);
  const day = nextDay ? addDays(base, 1) : base;
  const local = new Date(day.getFullYear(), day.getMonth(), day.getDate(), h, m, 0, 0);
  return format(local, "yyyy-MM-dd'T'HH:mm:ssxxx");
}

/** "HH:mm" of an instant in the browser's time zone, for a time input. */
export function toTimeInput(value: string | null | undefined): string {
  return value ? format(parseISO(value), 'HH:mm') : '';
}
