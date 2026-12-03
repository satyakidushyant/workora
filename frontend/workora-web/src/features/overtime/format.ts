import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { OvertimeRequest, OvertimeStatusCode } from './types';

export function overtimeTone(status: OvertimeStatusCode): BadgeTone {
  return status === 1 ? 'warning' : status === 3 ? 'success' : status === 4 ? 'danger' : 'neutral';
}

/** "HH:mm" from "HH:mm" or "HH:mm:ss". */
export function shortTime(value: string): string {
  return value.slice(0, 5);
}

/** Hours from start to end ("HH:mm"); an end at or before the start is the next day. Null when either is missing. */
export function hoursBetween(start: string, end: string): number | null {
  const m = (t: string) => { const [h, mi] = t.split(':').map(Number); return (h ?? 0) * 60 + (mi ?? 0); };
  if (!/^\d{2}:\d{2}/.test(start) || !/^\d{2}:\d{2}/.test(end)) return null;
  let minutes = m(end) - m(start);
  if (minutes <= 0) minutes += 24 * 60;
  return Math.round((minutes / 60) * 100) / 100;
}

/** "18:00 – 21:30", with "+1" when it ends the next day. */
export function timeRange(o: Pick<OvertimeRequest, 'startTime' | 'endTime'>): string {
  const s = shortTime(o.startTime);
  const e = shortTime(o.endTime);
  return `${s} – ${e}${e <= s ? ' +1' : ''}`;
}

/** Where a request is, in words for the employee. */
export function overtimeStage(o: Pick<OvertimeRequest, 'status' | 'payrollRunId'>): string {
  if (o.status === 1) return 'Waiting for the manager or HR';
  if (o.status === 3) return o.payrollRunId ? 'Paid with payroll' : 'Will be paid with the next payroll';
  if (o.status === 4) return 'Rejected';
  return 'Cancelled';
}
