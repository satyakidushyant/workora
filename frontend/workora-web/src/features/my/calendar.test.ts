import { describe, expect, it } from 'vitest';
import { addMonths, calendarWeeks, dayDetail, monthTitle, type CalendarDay } from './calendar';

const day = (date: string, extra: Partial<CalendarDay> = {}): CalendarDay => ({ date, status: 'none', isLate: false, isToday: false, isFuture: false, ...extra });

describe('attendance calendar', () => {
  it('moves months across years', () => {
    expect(addMonths('2026-12', 1)).toBe('2027-01');
    expect(addMonths('2026-01', -1)).toBe('2025-12');
    expect(monthTitle('2026-12')).toBe('December 2026');
  });
  it('lays days out in Monday-first weeks', () => {
    // 1 December 2026 is a Tuesday.
    const days = Array.from({ length: 31 }, (_, i) => day(`2026-12-${String(i + 1).padStart(2, '0')}`));
    const weeks = calendarWeeks(2026, 12, days);
    expect(weeks[0]![0]).toBeNull();
    expect(weeks[0]![1]!.date).toBe('2026-12-01');
    expect(weeks.every((w) => w.length === 7)).toBe(true);
    expect(weeks.flat().filter(Boolean)).toHaveLength(31);
  });
  it('describes a day', () => {
    expect(dayDetail(day('2026-12-01', { status: 'present', checkIn: '09:46', checkOut: '18:55' }))).toBe('09:46 – 18:55');
    expect(dayDetail(day('2026-12-11', { status: 'present', checkIn: '09:41' }))).toBe('09:41');
    expect(dayDetail(day('2026-12-25', { status: 'holiday', holidayName: 'Christmas' }))).toBe('Christmas');
    expect(dayDetail(day('2026-12-26', { status: 'weeklyOff' }))).toBeNull();
  });
});
