import { describe, expect, it } from 'vitest';
import { ofLimit, percent, usageTone, usedShare } from './format';

describe('dashboard format', () => {
  it('shows rates and limits plainly', () => {
    expect(percent(75)).toBe('75%');
    expect(percent(33.3)).toBe('33.3%');
    expect(percent(null)).toBe('—');
    expect(ofLimit(14, 25)).toBe('14 of 25');
    expect(ofLimit(14, null)).toBe('14');
  });

  it('warns as the plan fills up', () => {
    expect(usedShare(14, 25)).toBe(56);
    expect(usedShare(30, 25)).toBe(100);
    expect(usedShare(3, null)).toBeNull();
    expect(usageTone(56)).toBe('ok');
    expect(usageTone(84)).toBe('warn');
    expect(usageTone(100)).toBe('full');
    expect(usageTone(null)).toBe('ok');
  });
});
