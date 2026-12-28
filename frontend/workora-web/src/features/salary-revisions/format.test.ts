import { describe, expect, it } from 'vitest';
import { arrearState, arrearsText, changeText, defaultEffectiveFrom, previewSalary, reachesPaidMonths, revisionTone } from './format';

describe('previewSalary', () => {
  it('rounds a percentage to whole rupees like the API', () => {
    expect(previewSalary(33333, 1, 10)).toBe(36666);
    expect(previewSalary(25000, 1, 12.5)).toBe(28125);
    expect(previewSalary(25000, 1, -10)).toBe(22500);
  });
  it('adds an amount as it is', () => {
    expect(previewSalary(25000, 2, 2500.5)).toBe(27500.5);
    expect(previewSalary(25000, 2, -5000)).toBe(20000);
  });
});

describe('changeText', () => {
  it('shows the sign, the percentage and the amount', () => {
    expect(changeText({ change: 3000, changePercent: 10 })).toBe('+10% (+3,000.00)');
    expect(changeText({ change: -1500, changePercent: -5 })).toBe('−5% (−1,500.00)');
  });
});

describe('defaultEffectiveFrom', () => {
  it('is the first of next month, or the earliest open day if later', () => {
    expect(defaultEffectiveFrom('2026-06-10', null)).toBe('2026-07-01');
    expect(defaultEffectiveFrom('2026-12-10', null)).toBe('2027-01-01');
    expect(defaultEffectiveFrom('2026-06-10', '2026-08-01')).toBe('2026-08-01');
  });
});

describe('revisionTone', () => {
  it('marks approved and rejected', () => {
    expect(revisionTone(3)).toBe('success');
    expect(revisionTone(4)).toBe('danger');
  });
});

describe('arrears', () => {
  const arrear = (amount: number, payrollRunId: string | null) =>
    ({ periodYear: 2026, periodMonth: 6, month: 'June 2026', paidDays: 30, paidGross: 0, revisedGross: amount, amount, payrollRunId });

  it('says what is owed and what was paid', () => {
    expect(arrearsText({ arrears: [], arrearsTotal: 0 })).toBeNull();
    expect(arrearsText({ arrears: [arrear(4200, null), arrear(4200, null)], arrearsTotal: 8400 })).toBe('Arrears ₹8,400.00 to be paid');
    expect(arrearsText({ arrears: [arrear(4200, 'r-7'), arrear(4200, 'r-7')], arrearsTotal: 8400 })).toBe('Arrears ₹8,400.00 paid');
    expect(arrearsText({ arrears: [arrear(4200, 'r-7'), arrear(4200, null)], arrearsTotal: 8400 })).toBe('Arrears ₹4,200.00 of ₹8,400.00 paid');
    expect(arrearState({ payrollRunId: null })).toBe('With the next payroll');
  });

  it('knows a date in a paid month', () => {
    expect(reachesPaidMonths('2026-05-01', '2026-07-01')).toBe(true);
    expect(reachesPaidMonths('2026-07-01', '2026-07-01')).toBe(false);
    expect(reachesPaidMonths('2026-05-01', null)).toBe(false);
  });
});
