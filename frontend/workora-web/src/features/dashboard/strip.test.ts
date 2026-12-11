import { describe, expect, it } from 'vitest';
import { attendanceStrip } from './strip';

describe('attendanceStrip', () => {
  it('is empty without a headcount', () => {
    expect(attendanceStrip(0, 0, 0)).toEqual([]);
  });

  it('splits the headcount and the shares add up to 100', () => {
    const parts = attendanceStrip(3, 1, 1);
    expect(parts.map((p) => [p.key, p.count])).toEqual([['present', 1], ['leave', 1], ['notIn', 1]]);
    expect(parts.reduce((a, p) => a + p.share, 0)).toBe(100);
  });

  it('drops parts with nobody and caps counts at the headcount', () => {
    expect(attendanceStrip(10, 12, 3)).toEqual([{ key: 'present', label: 'In today', count: 10, share: 100 }]);
    expect(attendanceStrip(4, 0, 0)).toEqual([{ key: 'notIn', label: 'Not in yet', count: 4, share: 100 }]);
  });
});
