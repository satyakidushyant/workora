import { z } from 'zod';
import { LeaveMessages } from '@/features/leave/messages';

const date = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, LeaveMessages.ChooseDate);
const days = (label: string) =>
  z.number({ error: LeaveMessages.Enter(label) }).min(0, LeaveMessages.CannotBeNegative).max(366, LeaveMessages.AtMost366Days)
    .refine((n) => Number.isInteger(n * 2), LeaveMessages.UseWholeOrHalfDays);

export const leaveTypeSchema = z.object({
  name: z.string().trim().min(1, LeaveMessages.Required).max(100),
  code: z.string().trim().min(1, LeaveMessages.Required).max(50).regex(/^[A-Za-z0-9_-]+$/, LeaveMessages.LettersDigitsAndOnly),
  annualQuota: days('the yearly days'),
  requiresHrApproval: z.boolean(),
  allowNegativeBalance: z.boolean(),
  isPaid: z.boolean(),
  accrualMethod: z.union([z.literal(1), z.literal(2)], { error: LeaveMessages.ChooseHowCredited }),
  carryForwardLimit: days('the days carried forward'),
  isEncashable: z.boolean(),
  encashMaxDaysPerYear: days('the days that can be encashed'),
  encashMinBalance: days('the days to keep'),
  isActive: z.boolean(),
  description: z.string().trim().max(500).optional(),
}).refine((v) => !v.isEncashable || v.encashMaxDaysPerYear > 0, { path: ['encashMaxDaysPerYear'], message: LeaveMessages.EnterMaxEncashDays });
export type LeaveTypeForm = z.infer<typeof leaveTypeSchema>;

export const applyLeaveSchema = z
  .object({
    employeeId: z.number().int().positive().nullable(),
    forSomeoneElse: z.boolean(),
    leaveTypeId: z.number({ error: LeaveMessages.ChooseLeaveType }).int().positive(LeaveMessages.ChooseLeaveType),
    startDate: date,
    endDate: date,
    halfDay: z.boolean(),
    reason: z.string().trim().min(1, LeaveMessages.Required).max(500),
  })
  .superRefine((v, ctx) => {
    if (v.forSomeoneElse && !v.employeeId) ctx.addIssue({ code: 'custom', path: ['employeeId'], message: LeaveMessages.ChooseEmployee });
    if (v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: LeaveMessages.CannotBeBeforeStartDate });
    else if (v.endDate.slice(0, 4) !== v.startDate.slice(0, 4)) {
      ctx.addIssue({ code: 'custom', path: ['endDate'], message: LeaveMessages.ApplySeparatelyForEachYear });
    }
    if (v.halfDay && v.startDate !== v.endDate) ctx.addIssue({ code: 'custom', path: ['halfDay'], message: LeaveMessages.HalfDayMustStartAnd });
  });
export type ApplyLeaveForm = z.infer<typeof applyLeaveSchema>;

export const commentSchema = z.object({ comments: z.string().trim().max(500).optional() });
export type CommentForm = z.infer<typeof commentSchema>;

export const encashmentSchema = z.object({
  leaveTypeId: z.number({ error: LeaveMessages.Encashment.ChooseLeave }).int().positive(LeaveMessages.Encashment.ChooseLeave),
  days: z.number({ error: LeaveMessages.Encashment.EnterDays }).positive(LeaveMessages.Encashment.EnterDays).max(365)
    .refine((n) => Number.isInteger(n * 2), LeaveMessages.UseWholeOrHalfDays),
  reason: z.string().trim().max(500).optional(),
});
export type EncashmentForm = z.infer<typeof encashmentSchema>;

export const encashmentNoteSchema = z.object({ note: z.string().trim().max(500).optional() });
export type EncashmentNoteForm = z.infer<typeof encashmentNoteSchema>;

export const allocationSchema = z.object({ allocatedDays: days('the days') });
export type AllocationForm = z.infer<typeof allocationSchema>;
