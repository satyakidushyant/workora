import { describe, expect, it } from 'vitest';
import { documentHint, dueDaysLabel, dueLabel, groupByOwner, itemTone, percent, statusTone, todayIst } from './format';

describe('onboarding format', () => {
  it('says when an item is due', () => {
    expect(dueLabel('2026-12-04', '2026-12-04')).toBe('Due today');
    expect(dueLabel('2026-12-05', '2026-12-04')).toBe('Due tomorrow');
    expect(dueLabel('2026-12-10', '2026-12-04')).toBe('Due in 6 days');
    expect(dueLabel('2026-12-03', '2026-12-04')).toBe('1 day late');
    expect(dueLabel('2026-11-28', '2026-12-04')).toBe('6 days late');
    expect(dueLabel('2027-01-01', '2026-12-31')).toBe('Due tomorrow');
  });

  it('puts checklist due days in words', () => {
    expect(dueDaysLabel(0)).toBe('On joining day');
    expect(dueDaysLabel(1)).toBe('1 day after joining');
    expect(dueDaysLabel(7)).toBe('7 days after joining');
    expect(dueDaysLabel(-1)).toBe('1 day before joining');
    expect(dueDaysLabel(-3)).toBe('3 days before joining');
  });

  it('works out the share done', () => {
    expect(percent(0, 0)).toBe(0);
    expect(percent(1, 3)).toBe(33);
    expect(percent(12, 12)).toBe(100);
  });

  it('colours statuses and items', () => {
    expect(statusTone(1)).toBe('info');
    expect(statusTone(2)).toBe('success');
    expect(statusTone(3)).toBe('neutral');
    expect(itemTone({ status: 1, isOverdue: false })).toBe('info');
    expect(itemTone({ status: 1, isOverdue: true })).toBe('danger');
    expect(itemTone({ status: 2, isOverdue: false })).toBe('warning');
    expect(itemTone({ status: 3, isOverdue: true })).toBe('success');
    expect(itemTone({ status: 4, isOverdue: false })).toBe('neutral');
  });

  it('groups items by owner, employee first, empty groups left out', () => {
    const groups = groupByOwner([{ id: 1, owner: 2 as const }, { id: 2, owner: 5 as const }, { id: 3, owner: 1 as const }, { id: 4, owner: 2 as const }]);
    expect(groups.map((g) => g.owner)).toEqual([5, 1, 2]);
    expect(groups[2]?.items.map((i) => i.id)).toEqual([1, 4]);
  });

  it('takes today in India', () => {
    expect(todayIst(Date.parse('2026-12-03T18:29:00Z'))).toBe('2026-12-03');
    expect(todayIst(Date.parse('2026-12-03T18:31:00Z'))).toBe('2026-12-04');
  });

  it('tells the joiner where a document stands', () => {
    expect(documentHint({ status: 2, note: null })).toBe('Handed in. HR will check it.');
    expect(documentHint({ status: 1, note: 'Blurred' })).toBe('Sent back: Blurred. Hand in a new one.');
    expect(documentHint({ status: 1, note: null })).toBeNull();
    expect(documentHint({ status: 3, note: null })).toBeNull();
  });
});
