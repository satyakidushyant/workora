import { describe, expect, it } from 'vitest';
import { durationLabel, enrollmentTone, programTone, ratingLabel, seatsLabel, spanDays, whenLabel } from './format';

describe('training format', () => {
  it('says how long a program runs', () => {
    expect(durationLabel('2026-12-10', '2026-12-10')).toBe('1 day');
    expect(durationLabel('2026-12-10', '2026-12-12')).toBe('3 days');
    expect(durationLabel('2026-12-31', '2027-01-01')).toBe('2 days');
    expect(spanDays('2026-01-01', '2026-12-31')).toBe(365);
  });

  it('says where a program stands', () => {
    const p = { startDate: '2026-12-10', endDate: '2026-12-11' };
    expect(whenLabel(p, '2026-12-04')).toBe('Starts in 6 days');
    expect(whenLabel(p, '2026-12-09')).toBe('Starts tomorrow');
    expect(whenLabel(p, '2026-12-10')).toBe('Starts today');
    expect(whenLabel(p, '2026-12-11')).toBe('Running');
    expect(whenLabel(p, '2026-12-12')).toBe('Ended');
  });

  it('counts seats', () => {
    expect(seatsLabel({ enrolled: 4, capacity: null })).toBe('4 enrolled');
    expect(seatsLabel({ enrolled: 4, capacity: 20 })).toBe('4 of 20 seats');
  });

  it('sums up ratings', () => {
    expect(ratingLabel({ averageRating: null, feedbackCount: 0 })).toBeNull();
    expect(ratingLabel({ averageRating: 4, feedbackCount: 1 })).toBe('4 of 5 from 1 rating');
    expect(ratingLabel({ averageRating: 4.333, feedbackCount: 3 })).toBe('4.3 of 5 from 3 ratings');
  });

  it('colours statuses', () => {
    expect(programTone(1)).toBe('neutral');
    expect(programTone(2)).toBe('info');
    expect(programTone(3)).toBe('success');
    expect(programTone(4)).toBe('danger');
    expect(enrollmentTone(1)).toBe('info');
    expect(enrollmentTone(2)).toBe('success');
    expect(enrollmentTone(3)).toBe('warning');
    expect(enrollmentTone(4)).toBe('neutral');
  });
});
