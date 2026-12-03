import { z } from 'zod';
import { WorkedStatuses, type AttendanceStatusCode } from '../types';

const time = z.string().regex(/^$|^([01]\d|2[0-3]):[0-5]\d$/, 'Enter a time');

export const markSchema = z
  .object({
    status: z.number({ error: 'Choose a status' }).int().min(1, 'Choose a status').max(7),
    checkInTime: time,
    checkOutTime: time,
    outNextDay: z.boolean(),
    remarks: z.string().trim().max(500).optional(),
  })
  .superRefine((v, ctx) => {
    if (!WorkedStatuses.includes(v.status as AttendanceStatusCode)) return;
    if (!v.checkInTime) {
      ctx.addIssue({ code: 'custom', path: ['checkInTime'], message: 'Enter the check-in time' });
      return;
    }
    if (v.checkOutTime && !v.outNextDay && v.checkOutTime <= v.checkInTime) {
      ctx.addIssue({ code: 'custom', path: ['checkOutTime'], message: 'Must be after check-in. Tick "next day" for a night shift' });
    }
  });
export type MarkForm = z.infer<typeof markSchema>;

export const decisionSchema = z.object({ remarks: z.string().trim().max(500).optional() });
export type DecisionForm = z.infer<typeof decisionSchema>;
