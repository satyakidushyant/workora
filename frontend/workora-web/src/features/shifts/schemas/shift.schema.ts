import { z } from 'zod';
import { shiftMinutes } from '../time';

const time = z.string().regex(/^([01]\d|2[0-3]):[0-5]\d$/, 'Enter a time');
const minutes = (max: number, label: string) =>
  z.number({ error: `Enter ${label}` }).int('Whole minutes').min(0, 'Cannot be negative').max(max, `At most ${max} minutes`);

export const shiftSchema = z
  .object({
    name: z.string().trim().min(1, 'Required').max(100),
    code: z.string().trim().min(1, 'Required').max(50).regex(/^[A-Za-z0-9_-]+$/, 'Letters, digits, - and _ only'),
    startTime: time,
    endTime: time,
    spansMidnight: z.boolean(),
    gracePeriodMinutes: minutes(240, 'the grace period'),
    breakMinutes: minutes(480, 'the break'),
    branchId: z.number().int().positive().nullable(),
    description: z.string().trim().max(500).optional(),
  })
  .superRefine((v, ctx) => {
    if (v.startTime === v.endTime) {
      ctx.addIssue({ code: 'custom', path: ['endTime'], message: 'Start and end cannot be the same' });
      return;
    }
    if (!v.spansMidnight && v.endTime < v.startTime) {
      ctx.addIssue({ code: 'custom', path: ['endTime'], message: 'Ends before it starts. Tick "Ends the next day" for a night shift' });
      return;
    }
    if (v.spansMidnight && v.endTime > v.startTime) {
      ctx.addIssue({ code: 'custom', path: ['endTime'], message: 'A next-day shift must end earlier than it starts' });
      return;
    }
    if (v.breakMinutes >= shiftMinutes(v.startTime, v.endTime, v.spansMidnight)) {
      ctx.addIssue({ code: 'custom', path: ['breakMinutes'], message: 'The break must be shorter than the shift' });
    }
  });
export type ShiftForm = z.infer<typeof shiftSchema>;

const date = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Choose a date');

export const assignSchema = z
  .object({
    shiftId: z.number({ error: 'Choose a shift' }).int().positive('Choose a shift'),
    target: z.enum(['employee', 'department']),
    employeeId: z.number().int().positive().nullable(),
    departmentId: z.number().int().positive().nullable(),
    effectiveFrom: date,
    effectiveTo: z.string().optional(),
  })
  .superRefine((v, ctx) => {
    if (v.target === 'employee' && !v.employeeId) ctx.addIssue({ code: 'custom', path: ['employeeId'], message: 'Choose an employee' });
    if (v.target === 'department' && !v.departmentId) ctx.addIssue({ code: 'custom', path: ['departmentId'], message: 'Choose a department' });
    if (v.effectiveTo && v.effectiveTo < v.effectiveFrom) ctx.addIssue({ code: 'custom', path: ['effectiveTo'], message: 'Cannot be before the start date' });
  });
export type AssignForm = z.infer<typeof assignSchema>;
