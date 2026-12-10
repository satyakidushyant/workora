import { describe, expect, it } from 'vitest';
import { approveEffect, formatCheckOut, formatHours, formatTime, isOpenCorrection, toInstant, toTimeInput } from './format';
import { AttendanceMessages } from './messages';

describe('correction steps', () => {
  it('treats pending and waiting-for-HR requests as open', () => {
    expect(isOpenCorrection({ status: 1 })).toBe(true);
    expect(isOpenCorrection({ status: 4 })).toBe(true);
    expect(isOpenCorrection({ status: 5 })).toBe(false);
    expect(isOpenCorrection({ status: 2 })).toBe(false);
    expect(isOpenCorrection({ status: 3 })).toBe(false);
  });

  it('says what approving does', () => {
    expect(approveEffect({ status: 1 }, true)).toBe(AttendanceMessages.ApproveUpdates);
    expect(approveEffect({ status: 4 }, false)).toBe(AttendanceMessages.ApproveUpdates);
    expect(approveEffect({ status: 1 }, false)).toBe(AttendanceMessages.ApproveMayGoToHr);
  });
});

describe('attendance formatting', () => {
  it('formats hours', () => {
    expect(formatHours(8.5)).toBe('8 h 30 m');
    expect(formatHours(9)).toBe('9 h');
    expect(formatHours(0.25)).toBe('15 m');
    expect(formatHours(0)).toBe('—');
  });

  it('round-trips a local time through an instant', () => {
    const instant = toInstant('2026-12-03', '09:05');
    expect(instant.startsWith('2026-12-03T09:05:00')).toBe(true);
    expect(toTimeInput(instant)).toBe('09:05');
    expect(formatTime(instant)).toBe('09:05');
  });

  it('marks a check-out on the next day', () => {
    const out = toInstant('2026-12-03', '06:00', true);
    expect(out.startsWith('2026-12-04T06:00:00')).toBe(true);
    expect(formatCheckOut(out, '2026-12-03')).toBe('06:00 +1');
    expect(formatCheckOut(toInstant('2026-12-03', '18:00'), '2026-12-03')).toBe('18:00');
  });
});
