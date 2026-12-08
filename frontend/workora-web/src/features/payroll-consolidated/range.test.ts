import { describe, expect, it } from 'vitest';
import { monthLabel, monthSpan, rangeProblem } from './range';

describe('consolidated payroll months', () => {
  it('labels a month', () => {
    expect(monthLabel('2026-04')).toBe('Apr 2026');
    expect(monthLabel('bad')).toBe('bad');
  });

  it('counts months with both ends included', () => {
    expect(monthSpan('2026-04', '2026-04')).toBe(1);
    expect(monthSpan('2026-04', '2027-03')).toBe(12);
    expect(monthSpan('2025-01', '2026-12')).toBe(24);
    expect(monthSpan('2026-05', '2026-04')).toBe(0);
  });

  it('finds what is wrong with a range', () => {
    expect(rangeProblem('', '')).toBeNull();
    expect(rangeProblem('2026-04', '2026-12')).toBeNull();
    expect(rangeProblem('2025-01', '2026-12')).toBeNull();
    expect(rangeProblem('2025-01', '2027-01')).toBe('too-long');
    expect(rangeProblem('2026-05', '2026-04')).toBe('backwards');
  });
});
