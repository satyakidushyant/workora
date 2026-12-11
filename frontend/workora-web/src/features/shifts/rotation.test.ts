import { describe, expect, it } from 'vitest';
import { blocksToDays, cycleIndexOn, cycleProblem, daysToBlocks, rotationSummary, upcoming } from './rotation';

describe('rotation blocks', () => {
  it('expands and folds back', () => {
    const days = blocksToDays([{ shiftId: 'M', count: 3 }, { shiftId: null, count: 1 }, { shiftId: 'E', count: 2 }]);
    expect(days).toEqual(['M', 'M', 'M', null, 'E', 'E']);
    expect(daysToBlocks(days)).toEqual([{ shiftId: 'M', count: 3 }, { shiftId: null, count: 1 }, { shiftId: 'E', count: 2 }]);
  });

  it('ignores empty blocks', () => {
    expect(blocksToDays([{ shiftId: 'M', count: 0 }, { shiftId: 'E', count: 1 }])).toEqual(['E']);
  });
});

describe('cycleProblem', () => {
  it('needs a working day and at most 56 days', () => {
    expect(cycleProblem([])).toMatch(/at least one day/);
    expect(cycleProblem([null, null])).toMatch(/working day/);
    expect(cycleProblem(Array(57).fill('M'))).toMatch(/56/);
    expect(cycleProblem(['M', null])).toBeNull();
  });
});

describe('rotationSummary', () => {
  it('names runs by shift code', () => {
    expect(rotationSummary(['m', 'm', null, 'e'], (id) => id.toUpperCase())).toBe('2 × M · 1 off · 1 × E');
  });
});

describe('cycle position', () => {
  it('starts on the chosen day and wraps around', () => {
    expect(cycleIndexOn(4, '2026-12-01', 1, '2026-12-01')).toBe(0);
    expect(cycleIndexOn(4, '2026-12-01', 3, '2026-12-01')).toBe(2);
    expect(cycleIndexOn(4, '2026-12-01', 3, '2026-12-03')).toBe(0);
    expect(cycleIndexOn(4, '2026-12-01', 1, '2026-12-31')).toBe(2);
  });

  it('lists the coming days', () => {
    expect(upcoming(['M', null, 'E'], '2026-12-30', 2, 4)).toEqual([
      { date: '2026-12-30', shiftId: null },
      { date: '2026-12-31', shiftId: 'E' },
      { date: '2027-01-01', shiftId: 'M' },
      { date: '2027-01-02', shiftId: null },
    ]);
  });
});
