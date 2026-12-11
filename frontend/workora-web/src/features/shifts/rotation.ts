import { shiftDate } from '@/lib/dates';

/** A run of identical days in a cycle: `count` days of one shift, or of days off when `shiftId` is null. */
export interface RotationBlock { shiftId: string | null; count: number }

export const MAX_CYCLE_DAYS = 56;

/** Blocks expanded to one entry per cycle day. */
export function blocksToDays(blocks: RotationBlock[]): (string | null)[] {
  return blocks.flatMap((b) => Array.from({ length: Math.max(0, Math.floor(b.count)) }, () => b.shiftId));
}

/** Cycle days folded into runs of the same shift (or off). */
export function daysToBlocks(days: (string | null)[]): RotationBlock[] {
  const blocks: RotationBlock[] = [];
  for (const d of days) {
    const last = blocks[blocks.length - 1];
    if (last && last.shiftId === d) last.count += 1;
    else blocks.push({ shiftId: d, count: 1 });
  }
  return blocks;
}

/** What is wrong with a cycle, or null: it needs 1 to 56 days and at least one working day. */
export function cycleProblem(days: (string | null)[]): string | null {
  if (days.length === 0) return 'Add at least one day.';
  if (days.length > MAX_CYCLE_DAYS) return `A cycle can be at most ${MAX_CYCLE_DAYS} days.`;
  if (days.every((d) => d === null)) return 'Add at least one working day.';
  return null;
}

/** "6 × M · 1 off · 6 × E · 1 off", using each shift's code. */
export function rotationSummary(days: (string | null)[], codeOf: (shiftId: string) => string): string {
  return daysToBlocks(days).map((b) => (b.shiftId === null ? `${b.count} off` : `${b.count} × ${codeOf(b.shiftId)}`)).join(' · ');
}

/** The cycle day (0-based) worked on `date` by someone who works cycle day `startDay` (1-based) on `startDate`. */
export function cycleIndexOn(cycleDays: number, startDate: string, startDay: number, date: string): number {
  const diff = Math.round((Date.parse(`${date}T00:00:00Z`) - Date.parse(`${startDate}T00:00:00Z`)) / 86_400_000);
  return (((startDay - 1 + diff) % cycleDays) + cycleDays) % cycleDays;
}

/** The next `count` days from the start date: which shift (or off) each one is. */
export function upcoming(days: (string | null)[], startDate: string, startDay: number, count: number): { date: string; shiftId: string | null }[] {
  if (days.length === 0) return [];
  return Array.from({ length: count }, (_, i) => {
    const date = shiftDate(startDate, i);
    return { date, shiftId: days[cycleIndexOn(days.length, startDate, startDay, date)] ?? null };
  });
}
