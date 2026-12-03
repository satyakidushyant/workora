import { describe, expect, it } from 'vitest';
import { hoursBetween, overtimeStage, overtimeTone, timeRange } from './format';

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
    expect(overtimeStage({ status: 3, payrollRunId: 4 })).toMatch(/Paid/);
    expect(overtimeTone(1)).toBe('warning');
    expect(overtimeTone(5)).toBe('neutral');
  });
});
