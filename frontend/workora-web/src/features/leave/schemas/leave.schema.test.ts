import { describe, expect, it } from 'vitest';
import { encashmentSchema, leaveTypeSchema } from './leave.schema';

const type = {
  name: 'Earned leave', code: 'EL', annualQuota: 18, requiresHrApproval: false, allowNegativeBalance: false, isPaid: true, accrualMethod: 1,
  carryForwardLimit: 0, isEncashable: false, encashMaxDaysPerYear: 0, encashMinBalance: 0, isActive: true,
};

describe('leave schemas', () => {
  it('an encashable type needs a yearly limit', () => {
    expect(leaveTypeSchema.safeParse(type).success).toBe(true);
    expect(leaveTypeSchema.safeParse({ ...type, isEncashable: true }).success).toBe(false);
    expect(leaveTypeSchema.safeParse({ ...type, isEncashable: true, encashMaxDaysPerYear: 10, encashMinBalance: 5 }).success).toBe(true);
    expect(leaveTypeSchema.safeParse({ ...type, isEncashable: true, encashMaxDaysPerYear: 10, encashMinBalance: -1 }).success).toBe(false);
  });

  it('encashment asks for a type and whole or half days', () => {
    expect(encashmentSchema.safeParse({ leaveTypeId: 3, days: 2.5 }).success).toBe(true);
    expect(encashmentSchema.safeParse({ leaveTypeId: 3, days: 1.25 }).success).toBe(false);
    expect(encashmentSchema.safeParse({ leaveTypeId: 3, days: 0 }).success).toBe(false);
    expect(encashmentSchema.safeParse({ days: 1 }).success).toBe(false);
  });
});
