import { describe, expect, it } from 'vitest';
import { resignSchema, startExitSchema } from './exit.schema';

describe('resignSchema', () => {
  it('needs a date and a reason', () => {
    expect(resignSchema.safeParse({ lastWorkingDay: '2026-07-10', reason: 'Moving city' }).success).toBe(true);
    expect(resignSchema.safeParse({ lastWorkingDay: '', reason: 'Moving city' }).success).toBe(false);
    expect(resignSchema.safeParse({ lastWorkingDay: '2026-07-10', reason: '  ' }).success).toBe(false);
    expect(resignSchema.safeParse({ lastWorkingDay: '2026-07-10', reason: 'x'.repeat(501) }).success).toBe(false);
  });
});

describe('startExitSchema', () => {
  const ok = { employeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', type: 2 as const, lastWorkingDay: '2026-07-10', reason: 'Role made redundant' };
  it('accepts a usual exit and refuses no employee', () => {
    expect(startExitSchema.safeParse(ok).success).toBe(true);
    expect(startExitSchema.safeParse({ ...ok, employeeId: '' }).success).toBe(false);
    expect(startExitSchema.safeParse({ ...ok, type: 3 }).success).toBe(false);
  });
});
