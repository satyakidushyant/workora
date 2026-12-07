import { describe, expect, it } from 'vitest';
import { assetActions, assetTone, heldFor, repairState, repairTook } from './format';

describe('asset format', () => {
  it('offers the actions that fit the status', () => {
    expect(assetActions(1)).toEqual({ assign: true, takeBack: false, repair: true, repaired: false, retire: true });
    expect(assetActions(2)).toEqual({ assign: false, takeBack: true, repair: false, repaired: false, retire: false });
    expect(assetActions(3)).toMatchObject({ repaired: true, retire: true, assign: false });
    expect(Object.values(assetActions(4)).some(Boolean)).toBe(false);
  });

  it('tones and durations', () => {
    expect(assetTone(1)).toBe('success');
    expect(assetTone(4)).toBe('neutral');
    expect(heldFor('2026-11-01', '2026-11-01')).toBe('same day');
    expect(heldFor('2026-11-01', '2026-11-02')).toBe('1 day');
    expect(heldFor('2026-11-01', '2026-12-01')).toBe('30 days');
  });

  it('says what became of a repair and how long it took', () => {
    expect(repairState({ returnedDate: null, outcome: null })).toEqual({ label: 'In repair', tone: 'warning' });
    expect(repairState({ returnedDate: '2026-11-05', outcome: 1 })).toEqual({ label: 'Fixed', tone: 'success' });
    expect(repairState({ returnedDate: '2026-11-05', outcome: 2 })).toEqual({ label: 'Written off', tone: 'neutral' });
    expect(repairTook({ sentDate: '2026-11-01', returnedDate: '2026-11-05' }, '2026-12-01')).toBe('4 days');
    expect(repairTook({ sentDate: '2026-11-01', returnedDate: null }, '2026-11-02')).toBe('1 day');
  });
});
