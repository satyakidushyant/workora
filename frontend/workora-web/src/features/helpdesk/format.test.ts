import { describe, expect, it } from 'vitest';
import { ago, isOpen, nextStep, statusTone } from './format';

describe('helpdesk format', () => {
  const now = Date.parse('2026-12-03T12:00:00Z');

  it('says how long ago', () => {
    expect(ago('2026-12-03T11:59:40Z', now)).toBe('Just now');
    expect(ago('2026-12-03T11:15:00Z', now)).toBe('45 min ago');
    expect(ago('2026-12-03T07:00:00Z', now)).toBe('5 h ago');
    expect(ago('2026-12-02T11:00:00Z', now)).toBe('1 day ago');
    expect(ago('2026-11-29T12:00:00Z', now)).toBe('4 days ago');
    expect(ago('2026-11-01T12:00:00Z', now)).toBe('01 Nov 2026');
  });

  it('tells the employee what happens next', () => {
    expect(nextStep({ status: 1, assigneeName: null })).toMatch(/pick it up/);
    expect(nextStep({ status: 3, assigneeName: 'Ravi K' })).toBe('Ravi K is working on it.');
    expect(nextStep({ status: 4, assigneeName: 'Ravi K' })).toMatch(/reopen/);
  });

  it('knows which tickets are open', () => {
    expect([1, 2, 3, 4, 5].map((status) => isOpen({ status: status as 1 }))).toEqual([true, true, true, false, false]);
    expect(statusTone(1)).toBe('warning');
    expect(statusTone(4)).toBe('success');
  });
});
