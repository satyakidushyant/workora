import { describe, expect, it } from 'vitest';
import { defaultMoveDate, recordPeriod } from './format';

describe('recordPeriod', () => {
  it('shows both dates of a record that ended and the start of the current one', () => {
    expect(recordPeriod({ hireDate: '2024-01-15', leftOn: '2026-06-30' })).toContain('–');
    expect(recordPeriod({ hireDate: '2026-07-01', leftOn: null })).toMatch(/^since /);
  });
});

describe('defaultMoveDate', () => {
  it('is today unless the earliest allowed day is later', () => {
    expect(defaultMoveDate('2026-06-10', '2026-04-11')).toBe('2026-06-10');
    expect(defaultMoveDate('2026-06-10', '2026-07-01')).toBe('2026-07-01');
  });
});
