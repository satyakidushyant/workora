import { describe, expect, it } from 'vitest';
import { hoursBetween, overtimeStage, overtimeTone, paidInLabel, timeRange } from './format';

describe('overtime format', () => {
  it('works out hours, across midnight too', () => {
    expect(hoursBetween('18:00', '21:30')).toBe(3.5);
    expect(hoursBetween('22:00', '02:00')).toBe(4);
    expect(hoursBetween('', '02:00')).toBeNull();
  });

  it('shows the time range', () => {
    expect(timeRange({ startTime: '18:00:00', endTime: '21:30:00' })).toBe('18:00 – 21:30');
    expect(timeRange({ startTime: '22:00:00', endTime: '02:00:00' })).toBe('22:00 – 02:00 +1');
  });

  it('describes the stage and tone', () => {
    expect(overtimeStage({ status: 3, payrollRunId: null })).toMatch(/next payroll/);
    expect(overtimeStage({ status: 3, payrollRunId: 'r-4' })).toMatch(/Paid/);
    expect(overtimeTone(1)).toBe('warning');
    expect(overtimeTone(5)).toBe('neutral');
  });
});

describe('paidInLabel', () => {
  it('names the payroll month that paid a register line', () => {
    expect(paidInLabel({ payrollRunId: 'r-7', paidInMonth: 12, paidInYear: 2026 })).toBe('Paid in December 2026');
    expect(paidInLabel({ payrollRunId: 'r-7', paidInMonth: null, paidInYear: null })).toBe('Paid');
    expect(paidInLabel({ payrollRunId: null, paidInMonth: null, paidInYear: null })).toBe('Awaiting payroll');
  });
});
