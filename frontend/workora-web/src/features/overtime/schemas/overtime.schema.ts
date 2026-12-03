import { z } from 'zod';
import { hoursBetween } from '../format';
import { OvertimeMessages } from '@/features/overtime/messages';

const time = z.string().regex(/^\d{2}:\d{2}$/, OvertimeMessages.EnterTime);

export const overtimeSchema = z.object({
  overtimeDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, OvertimeMessages.EnterDate),
  startTime: time,
  endTime: time,
  reason: z.string().trim().min(1, OvertimeMessages.SayWhatOvertimeIsFor).max(500),
}).refine((v) => { const h = hoursBetween(v.startTime, v.endTime); return h !== null && h >= 0.5 && h <= 12; },
  { path: ['endTime'], message: OvertimeMessages.OvertimeMustBeBetween30 });
export type OvertimeForm = z.infer<typeof overtimeSchema>;

/** The date must be within the last 60 days or the next 30. */
export function overtimeDateProblem(date: string, today: string): string | null {
  const shift = (days: number) => {
    const [y, m, d] = today.split('-').map(Number);
    return new Date(Date.UTC(y ?? 1970, (m ?? 1) - 1, (d ?? 1) + days)).toISOString().slice(0, 10);
  };
  if (date < shift(-60)) return 'Ask within 60 days of the overtime';
  if (date > shift(30)) return 'Overtime can be planned at most 30 days ahead';
  return null;
}
