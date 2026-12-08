import type { ApprovalLevelInput, ApprovalStep } from './types';

/** The most levels a company's chain has (the server's PayrollApprovalLimits.MaxLevels). */
export const MAX_LEVELS = 5;
export const NAME_MAX = 50;

/** Moves the level at <index> one place up (-1) or down (+1); out of range leaves the list as it is. */
export function moveLevel<T>(levels: T[], index: number, by: -1 | 1): T[] {
  const to = index + by;
  if (index < 0 || index >= levels.length || to < 0 || to >= levels.length) return levels;
  const next = [...levels];
  [next[index], next[to]] = [next[to]!, next[index]!];
  return next;
}

/** What is wrong with the levels before saving, or null. */
export function levelsProblem(levels: ApprovalLevelInput[]): 'too-many' | 'name' | 'repeated' | 'role' | null {
  if (levels.length > MAX_LEVELS) return 'too-many';
  if (levels.some((l) => !l.name.trim() || l.name.trim().length > NAME_MAX)) return 'name';
  const names = levels.map((l) => l.name.trim().toUpperCase());
  if (new Set(names).size !== names.length) return 'repeated';
  if (levels.some((l) => !l.roleId)) return 'role';
  return null;
}

/** The level that would be waiting after the one waiting now signs, or null when that signature approves the run. */
export function levelAfterWaiting(steps: ApprovalStep[]): string | null {
  const open = steps.filter((s) => s.status !== 'Signed');
  return open.length > 1 ? open[1]!.name : null;
}
