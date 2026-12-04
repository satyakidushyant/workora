import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { ExitStatusCode } from './types';

export function exitTone(status: ExitStatusCode): BadgeTone {
  switch (status) {
    case 1: return 'warning';
    case 2: return 'info';
    case 3: return 'success';
    default: return 'neutral';
  }
}

/** A date <paramref name="days"/> after <paramref name="today"/> (yyyy-mm-dd), e.g. the usual 30-day notice. */
export function addDays(today: string, days: number): string {
  const d = new Date(`${today}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
}

/** Whether every clearance step is done. */
export function clearanceDone(e: { stepsDone: number; items: unknown[] }): boolean {
  return e.items.length > 0 && e.stepsDone === e.items.length;
}
