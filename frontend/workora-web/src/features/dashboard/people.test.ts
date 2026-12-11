import { describe, expect, it } from 'vitest';
import { whenLabel, yearsLabel } from './people';

describe('people widgets', () => {
  it('says when', () => {
    expect(whenLabel(0)).toBe('Today');
    expect(whenLabel(1)).toBe('Tomorrow');
    expect(whenLabel(12)).toBe('In 12 days');
  });
  it('counts years', () => {
    expect(yearsLabel(1)).toBe('1 year');
    expect(yearsLabel(3)).toBe('3 years');
  });
});
