/** Helpers for shift times. The API sends and expects "HH:mm:ss"; the time inputs use "HH:mm". */

export function toInputTime(apiTime: string): string {
  return apiTime.slice(0, 5);
}

export function toApiTime(inputTime: string): string {
  return inputTime.length === 5 ? `${inputTime}:00` : inputTime;
}

function minutesOf(time: string): number {
  const [h = '0', m = '0'] = time.split(':');
  return Number(h) * 60 + Number(m);
}

/** Length of a shift in minutes; a shift that ends the next day wraps past midnight. */
export function shiftMinutes(start: string, end: string, spansMidnight: boolean): number {
  const diff = minutesOf(end) - minutesOf(start);
  return spansMidnight && diff <= 0 ? diff + 24 * 60 : diff;
}

/** "8 h", "8 h 30 m", "45 m". */
export function formatMinutes(total: number): string {
  if (total <= 0) return '0 m';
  const h = Math.floor(total / 60);
  const m = total % 60;
  if (!h) return `${m} m`;
  return m ? `${h} h ${m} m` : `${h} h`;
}

/** "09:00 – 18:00", with "(next day)" for a night shift. */
export function formatShiftTimes(s: { startTime: string; endTime: string; spansMidnight: boolean }): string {
  return `${toInputTime(s.startTime)} – ${toInputTime(s.endTime)}${s.spansMidnight ? ' (next day)' : ''}`;
}

/** "Half day under 4 h · absent under 2 h", or null when the shift has no thresholds. */
export function dayThresholdsLabel(s: { halfDayHours: number | null; fullDayHours: number | null }): string | null {
  const parts: string[] = [];
  if (s.fullDayHours != null) parts.push(`Half day under ${formatMinutes(Math.round(s.fullDayHours * 60))}`);
  if (s.halfDayHours != null) parts.push(`${parts.length ? 'absent' : 'Absent'} under ${formatMinutes(Math.round(s.halfDayHours * 60))}`);
  return parts.length ? parts.join(' · ') : null;
}

/** Expected working time of a shift: its length minus the break. */
export function workMinutes(s: { startTime: string; endTime: string; spansMidnight: boolean; breakMinutes: number }): number {
  return Math.max(0, shiftMinutes(s.startTime, s.endTime, s.spansMidnight) - s.breakMinutes);
}
