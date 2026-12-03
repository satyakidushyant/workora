import { z } from 'zod';
import { WorkedStatuses, type AttendanceStatusCode } from '../types';
import { AttendanceMessages } from '@/features/attendance/messages';

const time = z.string().regex(/^$|^([01]\d|2[0-3]):[0-5]\d$/, AttendanceMessages.EnterTime);

export const markSchema = z
  .object({
    status: z.number({ error: AttendanceMessages.ChooseStatus }).int().min(1, AttendanceMessages.ChooseStatus).max(7),
    checkInTime: time,
    checkOutTime: time,
    outNextDay: z.boolean(),
    remarks: z.string().trim().max(500).optional(),
  })
  .superRefine((v, ctx) => {
    if (!WorkedStatuses.includes(v.status as AttendanceStatusCode)) return;
    if (!v.checkInTime) {
      ctx.addIssue({ code: 'custom', path: ['checkInTime'], message: AttendanceMessages.EnterCheckInTime });
      return;
    }
    if (v.checkOutTime && !v.outNextDay && v.checkOutTime <= v.checkInTime) {
      ctx.addIssue({ code: 'custom', path: ['checkOutTime'], message: AttendanceMessages.MustBeAfterCheckIn });
    }
  });
export type MarkForm = z.infer<typeof markSchema>;

export const decisionSchema = z.object({ remarks: z.string().trim().max(500).optional() });
export type DecisionForm = z.infer<typeof decisionSchema>;
