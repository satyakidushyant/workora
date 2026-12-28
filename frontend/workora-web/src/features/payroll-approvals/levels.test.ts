import { describe, expect, it } from 'vitest';
import { levelAfterWaiting, levelsProblem, moveLevel } from './levels';
import type { ApprovalStep } from './types';

const step = (name: string, status: ApprovalStep['status']): ApprovalStep => ({ level: 1, name, roleName: 'r', status, signedBy: null, signedAt: null });

describe('payroll approval levels', () => {
  it('moves a level up or down', () => {
    expect(moveLevel(['a', 'b', 'c'], 2, -1)).toEqual(['a', 'c', 'b']);
    expect(moveLevel(['a', 'b', 'c'], 0, 1)).toEqual(['b', 'a', 'c']);
    expect(moveLevel(['a', 'b'], 0, -1)).toEqual(['a', 'b']);
  });

  it('finds what is wrong before saving', () => {
    expect(levelsProblem([])).toBeNull();
    expect(levelsProblem([{ name: 'HR', roleId: 'r-1' }, { name: 'Finance', roleId: 'r-2' }])).toBeNull();
    expect(levelsProblem([{ name: ' ', roleId: 'r-1' }])).toBe('name');
    expect(levelsProblem([{ name: 'HR', roleId: 'r-1' }, { name: ' hr', roleId: 'r-2' }])).toBe('repeated');
    expect(levelsProblem([{ name: 'HR', roleId: '' }])).toBe('role');
    expect(levelsProblem(Array.from({ length: 6 }, (_, i) => ({ name: `L${i}`, roleId: 'r-1' })))).toBe('too-many');
  });

  it('says which level waits after the next signature', () => {
    expect(levelAfterWaiting([step('HR', 'Signed'), step('Finance', 'Waiting'), step('Leadership', 'Later')])).toBe('Leadership');
    expect(levelAfterWaiting([step('HR', 'Signed'), step('Finance', 'Waiting')])).toBeNull();
    expect(levelAfterWaiting([])).toBeNull();
  });
});
