import { describe, expect, it } from 'vitest';
import { dueText, sortTasks } from './format';
import type { Task } from './types';

describe('task format', () => {
  it('says how far off the due date is', () => {
    expect(dueText({ dueDate: '2026-12-03', status: 1 }, '2026-12-03')).toBe('Due today');
    expect(dueText({ dueDate: '2026-12-04', status: 2 }, '2026-12-03')).toBe('Due tomorrow');
    expect(dueText({ dueDate: '2026-12-08', status: 3 }, '2026-12-03')).toBe('Due in 5 days');
    expect(dueText({ dueDate: '2026-12-02', status: 1 }, '2026-12-03')).toBe('1 day late');
    expect(dueText({ dueDate: '2026-11-29', status: 1 }, '2026-12-03')).toBe('4 days late');
    expect(dueText({ dueDate: '2026-11-29', status: 4 }, '2026-12-03')).toBeNull();
  });

  it('puts the earliest due first, then the higher priority', () => {
    const t = (id: string, dueDate: string, priority: 1 | 2 | 3 | 4) => ({ id, dueDate, priority, status: 1, completedAt: null }) as unknown as Task;
    expect(sortTasks([t('t-1', '2026-12-09', 4), t('t-2', '2026-12-05', 1), t('t-3', '2026-12-05', 3)]).map((x) => x.id)).toEqual(['t-3', 't-2', 't-1']);
  });
});
