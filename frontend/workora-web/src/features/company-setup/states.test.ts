import { describe, expect, it } from 'vitest';
import { hasProfessionalTax, INDIAN_STATES, PT_STATES, stateLabel } from './states';

describe('branch states', () => {
  it('names a state by its code', () => {
    expect(stateLabel('MH')).toBe('Maharashtra');
    expect(stateLabel('ZZ')).toBe('ZZ');
    expect(stateLabel(null)).toBe('—');
  });

  it('knows which states deduct professional tax', () => {
    expect(hasProfessionalTax('KA')).toBe(true);
    expect(hasProfessionalTax('DL')).toBe(false);
    expect(hasProfessionalTax(undefined)).toBe(false);
    expect([...PT_STATES].every((c) => INDIAN_STATES.some((s) => s.code === c))).toBe(true);
  });
});
