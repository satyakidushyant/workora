import { describe, expect, it } from 'vitest';
import { daysBetween, monthRange, shiftDate } from './dates';

describe('date helpers', () => {
  it('finds month bounds, including leap February', () => {
    expect(monthRange('2026-12')).toEqual({ year: 2026, month: 12, start: '2026-12-01', end: '2026-12-31' });
    expect(monthRange('2028-02').end).toBe('2028-02-29');
  });

  it('steps across month ends', () => {
    expect(shiftDate('2026-12-31', 1)).toBe('2027-01-01');
    expect(daysBetween('2026-11-29', '2026-12-02')).toEqual(['2026-11-29', '2026-11-30', '2026-12-01', '2026-12-02']);
  });
});
