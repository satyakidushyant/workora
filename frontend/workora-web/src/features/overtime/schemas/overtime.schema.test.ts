import { describe, expect, it } from 'vitest';
import { overtimeDateProblem, overtimeSchema } from './overtime.schema';

describe('overtime schema', () => {
  const ok = { overtimeDate: '2026-12-01', startTime: '18:00', endTime: '21:00', reason: 'Release' };

  it('accepts a valid request, including one past midnight', () => {
    expect(overtimeSchema.safeParse(ok).success).toBe(true);
    expect(overtimeSchema.safeParse({ ...ok, startTime: '22:00', endTime: '01:00' }).success).toBe(true);
  });

  it('rejects too short, too long or missing reason', () => {
    expect(overtimeSchema.safeParse({ ...ok, endTime: '18:15' }).success).toBe(false);
    expect(overtimeSchema.safeParse({ ...ok, startTime: '06:00', endTime: '19:00' }).success).toBe(false);
    expect(overtimeSchema.safeParse({ ...ok, reason: ' ' }).success).toBe(false);
  });

  it('checks the date window', () => {
    expect(overtimeDateProblem('2026-09-01', '2026-12-03')).toMatch(/60 days/);
    expect(overtimeDateProblem('2027-01-10', '2026-12-03')).toMatch(/30 days/);
    expect(overtimeDateProblem('2026-12-10', '2026-12-03')).toBeNull();
  });
});
