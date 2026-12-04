import { describe, expect, it } from 'vitest';
import { barPercent, changeLabel, cleanQuery, moneyShort, monthYearShort, percentLabel, recentYears } from './format';

describe('report format', () => {
  it('labels percentages and changes', () => {
    expect(percentLabel(17.39)).toBe('17.4%');
    expect(percentLabel(null)).toBe('—');
    expect(changeLabel(4.2)).toBe('+4.2%');
    expect(changeLabel(-3)).toBe('−3%');
    expect(changeLabel(0)).toBe('0%');
    expect(changeLabel(undefined)).toBe('—');
  });

  it('shortens amounts the Indian way', () => {
    expect(moneyShort(950)).toBe('₹950');
    expect(moneyShort(45_500)).toBe('₹45.5K');
    expect(moneyShort(259_000)).toBe('₹2.6L');
    expect(moneyShort(34_000_000)).toBe('₹3.4Cr');
  });

  it('sizes bars against the longest and keeps small ones visible', () => {
    expect(barPercent(5, 10)).toBe(50);
    expect(barPercent(1, 1000)).toBe(2);
    expect(barPercent(0, 10)).toBe(0);
    expect(barPercent(3, 0)).toBe(0);
  });

  it('names months and years', () => {
    expect(monthYearShort(11, 2026)).toBe('Nov 26');
    expect(recentYears(new Date(2026, 11, 4), 3)).toEqual([2026, 2025, 2024]);
  });

  it('drops empty choices', () => {
    expect(cleanQuery({ year: 2026, month: undefined, allCompanies: false })).toEqual({ year: 2026 });
    expect(cleanQuery({ allCompanies: true })).toEqual({ allCompanies: true });
  });
});
