import { describe, expect, it } from 'vitest';
import { shiftSchema } from './shift.schema';

const base = {
  name: 'General', code: 'GEN', startTime: '09:00', endTime: '18:00', spansMidnight: false, gracePeriodMinutes: 15, breakMinutes: 60,
  halfDayHours: null, fullDayHours: null, branchId: null, description: '',
};
const errorPath = (v: object) => {
  const r = shiftSchema.safeParse({ ...base, ...v });
  return r.success ? null : r.error.issues[0]?.path[0];
};

describe('shift schema: day thresholds', () => {
  it('accepts no thresholds, either one or both', () => {
    expect(errorPath({})).toBeNull();
    expect(errorPath({ fullDayHours: 8 })).toBeNull();
    expect(errorPath({ halfDayHours: 4 })).toBeNull();
    expect(errorPath({ halfDayHours: 4, fullDayHours: 7.5 })).toBeNull();
    expect(errorPath({ startTime: '22:00', endTime: '06:00', spansMidnight: true, halfDayHours: 4, fullDayHours: 8 })).toBeNull();
  });

  it('keeps them within the shift and the half day below the full day', () => {
    expect(errorPath({ halfDayHours: 0 })).toBe('halfDayHours');
    expect(errorPath({ halfDayHours: 9 })).toBe('halfDayHours');
    expect(errorPath({ fullDayHours: 9.5 })).toBe('fullDayHours');
    expect(errorPath({ halfDayHours: 5, fullDayHours: 5 })).toBe('halfDayHours');
    expect(errorPath({ fullDayHours: 7.3 })).toBe('fullDayHours');
  });
});
