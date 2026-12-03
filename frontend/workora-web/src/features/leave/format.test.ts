import { describe, expect, it } from 'vitest';
import { estimateDays, formatDays, formatLeaveRange, leaveTone } from './format';

describe('leave format', () => {
  it('formats day counts', () => {
    expect(formatDays(1)).toBe('1 day');
    expect(formatDays(0.5)).toBe('0.5 day');
    expect(formatDays(2.5)).toBe('2.5 days');
    expect(formatDays(3)).toBe('3 days');
  });

  it('formats ranges compactly', () => {
    expect(formatLeaveRange('2026-12-07', '2026-12-07')).toBe('07 Dec 2026');
    expect(formatLeaveRange('2026-12-07', '2026-12-09')).toBe('07 – 09 Dec 2026');
    expect(formatLeaveRange('2026-11-30', '2026-12-02')).toBe('30 Nov – 02 Dec 2026');
    expect(formatLeaveRange('2026-12-31', '2027-01-01')).toBe('31 Dec 2026 – 01 Jan 2027');
  });

  it('estimates days', () => {
    expect(estimateDays('2026-12-07', '2026-12-09', false)).toBe(3);
    expect(estimateDays('2026-12-07', '2026-12-07', true)).toBe(0.5);
    expect(estimateDays('2026-12-09', '2026-12-07', false)).toBe(0);
    expect(estimateDays('', '2026-12-07', false)).toBe(0);
  });

  it('colours statuses', () => {
    expect(leaveTone(1)).toBe('warning');
    expect(leaveTone(3)).toBe('success');
    expect(leaveTone(4)).toBe('danger');
  });
});
