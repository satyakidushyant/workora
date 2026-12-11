import { describe, expect, it } from 'vitest';
import { weeklyOffPolicySchema } from './holiday.schema';

const ok = { name: 'Weekend', days: [0, 6], alternateSaturdays: false, branchIds: ['00000000-0000-0000-0000-000000000001'] };

describe('weekly-off policy form', () => {
  it('accepts a name, days and branches', () => {
    expect(weeklyOffPolicySchema.safeParse(ok).success).toBe(true);
    expect(weeklyOffPolicySchema.safeParse({ ...ok, branchIds: [] }).success).toBe(true);
  });

  it('needs a name and between one and six days', () => {
    expect(weeklyOffPolicySchema.safeParse({ ...ok, name: '  ' }).success).toBe(false);
    expect(weeklyOffPolicySchema.safeParse({ ...ok, days: [] }).success).toBe(false);
    expect(weeklyOffPolicySchema.safeParse({ ...ok, days: [0, 1, 2, 3, 4, 5, 6] }).success).toBe(false);
  });
});
