import { describe, expect, it } from 'vitest';
import { cycleProgress, cycleProgressText, ratingText } from './format';

describe('performance format', () => {
  it('names ratings', () => {
    expect(ratingText(4)).toBe('4 · Exceeds expectations');
    expect(ratingText(null)).toBe('—');
  });

  it('shows how far a cycle is', () => {
    const c = { total: 8, selfReview: 2, managerReview: 1, readyToFinalize: 2, finalized: 3 };
    expect(cycleProgress(c)).toBe(38);
    expect(cycleProgressText(c)).toBe('3 of 8 final');
    expect(cycleProgress({ ...c, total: 0, finalized: 0 })).toBe(0);
    expect(cycleProgressText({ ...c, total: 0 })).toBe('Nobody added yet');
  });
});
