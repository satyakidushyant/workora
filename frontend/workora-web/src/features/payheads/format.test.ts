import { describe, expect, it } from 'vitest';
import { addable, split, valueText } from './format';
import type { Payhead } from './types';

const p = (id: string, code: string, name: string, type: 1 | 2 = 1, isActive = true) =>
  ({ id, code, name, type, category: 1, calculationType: 1, defaultValue: 0, isTaxable: true, isActive, isStatutory: false, usedIn: 0, canChangeCode: true, canDelete: true }) as Payhead;

describe('valueText', () => {
  it('reads a percentage of basic or gross', () => {
    expect(valueText({ calculationType: 2, defaultValue: 40 })).toBe('40% of basic');
    expect(valueText({ calculationType: 3, defaultValue: 0.75 })).toBe('0.75% of gross');
    expect(valueText({ calculationType: 4, defaultValue: 0, formula: 'MIN(BASIC * 0.12, 1800)' })).toBe('= MIN(BASIC * 0.12, 1800)');
    expect(valueText({ calculationType: 1, defaultValue: 1600 })).toContain('a month');
  });
});

describe('split', () => {
  it('puts earnings and deductions apart, by name', () => {
    const { earnings, deductions } = split([p('p-1', 'PF', 'Provident fund', 2), p('p-2', 'MED', 'Medical'), p('p-3', 'HRA', 'House rent')]);
    expect(earnings.map((x) => x.code)).toEqual(['HRA', 'MED']);
    expect(deductions.map((x) => x.code)).toEqual(['PF']);
  });
});

describe('addable', () => {
  it('offers active payheads not in the form yet, earnings first', () => {
    const items = [p('p-1', 'PF', 'Provident fund', 2), p('p-2', 'HRA', 'House rent'), p('p-3', 'OLD', 'Old', 1, false), p('p-4', 'MED', 'Medical')];
    expect(addable(items, [' hra ']).map((x) => x.code)).toEqual(['MED', 'PF']);
  });
});
