import { describe, expect, it } from 'vitest';
import { formatCheckOut, formatHours, formatTime, toInstant, toTimeInput } from './format';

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
