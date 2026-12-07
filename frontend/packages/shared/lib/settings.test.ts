import { describe, expect, it } from 'vitest';
import { amount, changedValues, draftProblem, rangeText, valueText } from './settings';
import type { CompanySetting } from '../types/settings';

const s = (key: string, value: number, defaultValue: number, extra: Partial<CompanySetting> = {}): CompanySetting => ({
  key, label: key, description: '', unit: 'days', value, defaultValue, min: 1, max: 365, wholeNumber: true, isDefault: value === defaultValue, ...extra,
});

describe('amount and valueText', () => {
  it('shows a switch as On or Off', () => {
    const sw = s('attendance.hrConfirmsCorrections', 0, 0, { unit: '', min: 0, max: 1, isSwitch: true });
    expect(valueText(sw, 1)).toBe('On');
    expect(valueText(sw, 0)).toBe('Off');
    expect(draftProblem(sw, '1')).toBeNull();
    expect(draftProblem(sw, '2')).not.toBeNull();
  });

  it('group digits the Indian way', () => {
    expect(amount(500000)).toBe('5,00,000');
    expect(amount(1500.5)).toBe('1,500.5');
  });
  it('put the rupee sign first and other units after', () => {
    expect(valueText({ unit: '₹' }, 1000000)).toBe('₹10,00,000');
    expect(valueText({ unit: 'days' }, 60)).toBe('60 days');
  });
});

describe('draftProblem', () => {
  const days = s('overtime.maxDaysBack', 60, 60);
  it('follows the API rules', () => {
    expect(draftProblem(days, '')).toBe('Enter a value.');
    expect(draftProblem(days, 'abc')).toBe('Enter a value.');
    expect(draftProblem(days, '2.5')).toBe('Enter a whole number.');
    expect(draftProblem(days, '400')).toBe('Enter a value from 1 to 365.');
    expect(draftProblem(days, '30')).toBeNull();
    expect(draftProblem(s('payroll.overtimeRate', 2, 2, { wholeNumber: false, min: 1, max: 4 }), '1.5')).toBeNull();
  });
});

describe('changedValues', () => {
  it('sends only what changed, and the usual value as a reset', () => {
    const items = [s('a', 60, 60), s('b', 10, 60), s('c', 5, 60), s('d', 7, 7)];
    expect(changedValues(items, { a: '60', b: '60', c: '12', d: '7' })).toEqual([
      { key: 'b', value: null },
      { key: 'c', value: 12 },
    ]);
    expect(changedValues(items, {})).toEqual([]);
  });
});

describe('a setting where 0 means off', () => {
  const hours = s('overtime.firstRateHours', 0, 0, { unit: 'hours', min: 0.5, max: 12, wholeNumber: false, zeroText: 'Off' });
  it('takes 0 or its range', () => {
    expect(valueText(hours, 0)).toBe('Off');
    expect(valueText(hours, 2)).toBe('2 hours');
    expect(draftProblem(hours, '0')).toBeNull();
    expect(draftProblem(hours, '0.25')).toBe('Enter 0 (off) or a value from 0.5 to 12.');
    expect(rangeText(hours)).toBe('0 (off), or from 0.5 to 12');
    expect(rangeText(s('loans.maxTenureMonths', 60, 60))).toBe('From 1 to 365');
  });
});
