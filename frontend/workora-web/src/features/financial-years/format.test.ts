import { describe, expect, it } from 'vitest';
import { datesProblem, monthsBetween, newestFirst, spanText } from './format';
import type { FinancialYear } from './types';

const y = (id: number, startDate: string, endDate: string) =>
  ({ id, name: `Y${id}`, startDate, endDate, months: 12, isCurrent: false, isClosed: false, containsToday: false, status: 'Open', actions: {} }) as unknown as FinancialYear;

describe('spanText', () => {
  it('shows the first and last month', () => {
    expect(spanText({ startDate: '2026-04-01', endDate: '2027-03-31' })).toBe('Apr 2026 – Mar 2027');
  });
});

describe('monthsBetween', () => {
  it('counts whole months', () => {
    expect(monthsBetween('2026-04-01', '2027-03-31')).toBe(12);
    expect(monthsBetween('2026-01-01', '2026-12-31')).toBe(12);
    expect(monthsBetween('2026-01-01', '2027-03-31')).toBe(15);
  });
});

describe('datesProblem', () => {
  it('accepts a usual year', () => {
    expect(datesProblem('2026-04-01', '2027-03-31')).toBeNull();
  });
  it('needs the 1st and the last day', () => {
    expect(datesProblem('2026-04-02', '2027-03-31')?.field).toBe('startDate');
    expect(datesProblem('2026-04-01', '2027-03-30')?.field).toBe('endDate');
    expect(datesProblem('2028-02-01', '2028-02-29')).toBeNull();
  });
  it('refuses an end before the start and more than 15 months', () => {
    expect(datesProblem('2026-04-01', '2026-03-31')?.field).toBe('endDate');
    expect(datesProblem('2026-01-01', '2027-04-30')?.field).toBe('endDate');
  });
});

describe('newestFirst', () => {
  it('sorts by start date, newest first', () => {
    expect(newestFirst([y(1, '2024-04-01', '2025-03-31'), y(2, '2026-04-01', '2027-03-31'), y(3, '2025-04-01', '2026-03-31')]).map((i) => i.id)).toEqual([2, 3, 1]);
  });
});
