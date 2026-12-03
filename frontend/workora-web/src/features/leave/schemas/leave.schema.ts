import { z } from 'zod';

const date = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Choose a date');
const days = (label: string) =>
  z.number({ error: `Enter ${label}` }).min(0, 'Cannot be negative').max(366, 'At most 366 days')
    .refine((n) => Number.isInteger(n * 2), 'Use whole or half days');

export const leaveTypeSchema = z.object({
  name: z.string().trim().min(1, 'Required').max(100),
  code: z.string().trim().min(1, 'Required').max(50).regex(/^[A-Za-z0-9_-]+$/, 'Letters, digits, - and _ only'),
  annualQuota: days('the yearly days'),
  requiresHrApproval: z.boolean(),
  allowNegativeBalance: z.boolean(),
  isActive: z.boolean(),
  description: z.string().trim().max(500).optional(),
});
export type LeaveTypeForm = z.infer<typeof leaveTypeSchema>;

export const applyLeaveSchema = z
  .object({
    employeeId: z.number().int().positive().nullable(),
    forSomeoneElse: z.boolean(),
    leaveTypeId: z.number({ error: 'Choose a leave type' }).int().positive('Choose a leave type'),
    startDate: date,
    endDate: date,
    halfDay: z.boolean(),
    reason: z.string().trim().min(1, 'Required').max(500),
  })
  .superRefine((v, ctx) => {
    if (v.forSomeoneElse && !v.employeeId) ctx.addIssue({ code: 'custom', path: ['employeeId'], message: 'Choose an employee' });
    if (v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: 'Cannot be before the start date' });
    else if (v.endDate.slice(0, 4) !== v.startDate.slice(0, 4)) {
      ctx.addIssue({ code: 'custom', path: ['endDate'], message: 'Apply separately for each year' });
    }
    if (v.halfDay && v.startDate !== v.endDate) ctx.addIssue({ code: 'custom', path: ['halfDay'], message: 'A half day must start and end on the same day' });
  });
export type ApplyLeaveForm = z.infer<typeof applyLeaveSchema>;

export const commentSchema = z.object({ comments: z.string().trim().max(500).optional() });
export type CommentForm = z.infer<typeof commentSchema>;

export const allocationSchema = z.object({ allocatedDays: days('the days') });
export type AllocationForm = z.infer<typeof allocationSchema>;
