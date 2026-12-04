import { describe, expect, it } from 'vitest';
import { addDays, clearanceDone, exitTone } from './format';

describe('addDays', () => {
  it('moves across months and years', () => {
    expect(addDays('2026-06-10', 30)).toBe('2026-07-10');
    expect(addDays('2026-12-15', 30)).toBe('2027-01-14');
    expect(addDays('2026-06-10', 0)).toBe('2026-06-10');
  });
});

describe('clearanceDone', () => {
  it('is true only when every step is done', () => {
    expect(clearanceDone({ stepsDone: 5, items: [1, 2, 3, 4, 5] })).toBe(true);
    expect(clearanceDone({ stepsDone: 4, items: [1, 2, 3, 4, 5] })).toBe(false);
    expect(clearanceDone({ stepsDone: 0, items: [] })).toBe(false);
  });
});

describe('exitTone', () => {
  it('marks waiting and completed', () => {
    expect(exitTone(1)).toBe('warning');
    expect(exitTone(3)).toBe('success');
    expect(exitTone(4)).toBe('neutral');
  });
});
