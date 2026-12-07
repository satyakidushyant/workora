import { z } from 'zod';
import { shiftMinutes } from '../time';
import { ShiftMessages } from '@/features/shifts/messages';

const time = z.string().regex(/^([01]\d|2[0-3]):[0-5]\d$/, ShiftMessages.EnterTime);
/** Optional hours in quarter-hour steps; an empty field is null. */
const hours = z.number().positive(ShiftMessages.MoreThanZero).multipleOf(0.25, ShiftMessages.QuarterHours).nullable();
const minutes = (max: number, label: string) =>
  z.number({ error: ShiftMessages.Enter(label) }).int(ShiftMessages.WholeMinutes).min(0, ShiftMessages.CannotBeNegative).max(max, ShiftMessages.AtMostMinutes(max));

export const shiftSchema = z
  .object({
    name: z.string().trim().min(1, ShiftMessages.Required).max(100),
    code: z.string().trim().min(1, ShiftMessages.Required).max(50).regex(/^[A-Za-z0-9_-]+$/, ShiftMessages.LettersDigitsAndOnly),
    startTime: time,
    endTime: time,
    spansMidnight: z.boolean(),
    gracePeriodMinutes: minutes(240, 'the grace period'),
    breakMinutes: minutes(480, 'the break'),
    halfDayHours: hours,
    fullDayHours: hours,
    branchId: z.number().int().positive().nullable(),
    description: z.string().trim().max(500).optional(),
  })
  .superRefine((v, ctx) => {
    if (v.startTime === v.endTime) {
      ctx.addIssue({ code: 'custom', path: ['endTime'], message: ShiftMessages.StartAndEndCannotBe });
      return;
    }
    if (!v.spansMidnight && v.endTime < v.startTime) {
      ctx.addIssue({ code: 'custom', path: ['endTime'], message: ShiftMessages.EndsBeforeItStartsTick });
      return;
    }
    if (v.spansMidnight && v.endTime > v.startTime) {
      ctx.addIssue({ code: 'custom', path: ['endTime'], message: ShiftMessages.NextDayShiftMustEnd });
      return;
    }
    const length = shiftMinutes(v.startTime, v.endTime, v.spansMidnight);
    if (v.breakMinutes >= length) {
      ctx.addIssue({ code: 'custom', path: ['breakMinutes'], message: ShiftMessages.BreakMustBeShorterThan });
    }
    if (v.halfDayHours != null && v.halfDayHours * 60 >= length) {
      ctx.addIssue({ code: 'custom', path: ['halfDayHours'], message: ShiftMessages.HalfDayShorterThanShift });
    }
    if (v.fullDayHours != null && v.fullDayHours * 60 > length) {
      ctx.addIssue({ code: 'custom', path: ['fullDayHours'], message: ShiftMessages.FullDayNoLongerThanShift });
    }
    if (v.halfDayHours != null && v.fullDayHours != null && v.halfDayHours >= v.fullDayHours) {
      ctx.addIssue({ code: 'custom', path: ['halfDayHours'], message: ShiftMessages.HalfDayBelowFullDay });
    }
  });
export type ShiftForm = z.infer<typeof shiftSchema>;

const date = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, ShiftMessages.ChooseDate);

export const assignSchema = z
  .object({
    shiftId: z.number({ error: ShiftMessages.ChooseShift }).int().positive(ShiftMessages.ChooseShift),
    target: z.enum(['employee', 'department']),
    employeeId: z.number().int().positive().nullable(),
    departmentId: z.number().int().positive().nullable(),
    effectiveFrom: date,
    effectiveTo: z.string().optional(),
  })
  .superRefine((v, ctx) => {
    if (v.target === 'employee' && !v.employeeId) ctx.addIssue({ code: 'custom', path: ['employeeId'], message: ShiftMessages.ChooseEmployee });
    if (v.target === 'department' && !v.departmentId) ctx.addIssue({ code: 'custom', path: ['departmentId'], message: ShiftMessages.ChooseDepartment });
    if (v.effectiveTo && v.effectiveTo < v.effectiveFrom) ctx.addIssue({ code: 'custom', path: ['effectiveTo'], message: ShiftMessages.CannotBeBeforeStartDate });
  });
export type AssignForm = z.infer<typeof assignSchema>;
