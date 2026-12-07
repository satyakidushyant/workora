import { describe, expect, it } from 'vitest';
import { dayThresholdsLabel, formatMinutes, formatShiftTimes, shiftMinutes, toApiTime, toInputTime, workMinutes } from './time';

describe('shift time helpers', () => {
  it('converts between API and input times', () => {
    expect(toInputTime('09:30:00')).toBe('09:30');
    expect(toApiTime('09:30')).toBe('09:30:00');
    expect(toApiTime('09:30:00')).toBe('09:30:00');
  });

  it('measures day and night shifts', () => {
    expect(shiftMinutes('09:00', '18:00', false)).toBe(540);
    expect(shiftMinutes('22:00', '06:00', true)).toBe(480);
    expect(workMinutes({ startTime: '22:00:00', endTime: '06:00:00', spansMidnight: true, breakMinutes: 30 })).toBe(450);
  });

  it('formats durations and times', () => {
    expect(formatMinutes(510)).toBe('8 h 30 m');
    expect(formatMinutes(480)).toBe('8 h');
    expect(formatMinutes(45)).toBe('45 m');
    expect(formatShiftTimes({ startTime: '22:00:00', endTime: '06:00:00', spansMidnight: true })).toBe('22:00 – 06:00 (next day)');
  });
});

describe('dayThresholdsLabel', () => {
  it('describes the short-day thresholds of a shift', () => {
    expect(dayThresholdsLabel({ halfDayHours: 4, fullDayHours: 7.5 })).toBe('Half day under 7 h 30 m · absent under 4 h');
    expect(dayThresholdsLabel({ halfDayHours: null, fullDayHours: 8 })).toBe('Half day under 8 h');
    expect(dayThresholdsLabel({ halfDayHours: 3, fullDayHours: null })).toBe('Absent under 3 h');
    expect(dayThresholdsLabel({ halfDayHours: null, fullDayHours: null })).toBeNull();
  });
});
