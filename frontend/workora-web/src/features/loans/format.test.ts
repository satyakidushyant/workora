import { describe, expect, it } from 'vitest';
import { closureLabel, estimateInstalments, firstDueMonth, loanTone, repaidPercent } from './format';

describe('loan format', () => {
  it('names how a loan was closed early, only once it is closed', () => {
    expect(closureLabel({ status: 3, closureKind: 1 })).toBe('Paid off');
    expect(closureLabel({ status: 3, closureKind: 2 })).toBe('Written off');
    expect(closureLabel({ status: 3, closureKind: null })).toBeNull();
    expect(closureLabel({ status: 2, closureKind: 1 })).toBeNull();
  });

  it('splits a loan into equal instalments with the rounding at the end', () => {
    expect(estimateInstalments(10000, 3)).toEqual({ emi: 3333.33, last: 3333.34 });
    expect(estimateInstalments(5000, 1)).toEqual({ emi: 5000, last: 5000 });
    expect(estimateInstalments(0, 3)).toBeNull();
    expect(estimateInstalments(1000, 0)).toBeNull();
  });

  it('names the first repayment month', () => {
    expect(firstDueMonth('2026-01-20')).toBe('February 2026');
    expect(firstDueMonth('2026-12-05')).toBe('January 2027');
  });

  it('shows progress and tones', () => {
    expect(repaidPercent(10000, 2500)).toBe(25);
    expect(repaidPercent(0, 0)).toBe(0);
    expect(loanTone(1)).toBe('warning');
    expect(loanTone(6)).toBe('warning');
    expect(loanTone(4)).toBe('danger');
    expect(loanTone(5)).toBe('neutral');
  });
});
