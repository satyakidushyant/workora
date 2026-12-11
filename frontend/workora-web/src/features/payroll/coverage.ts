import type { PayrollCoverage } from './types';

export type RunScope = 'company' | 'branch';

/** What the Run payroll dialog may offer for a month: the company or a branch, never both in one month. */
export function scopeChoices(c: PayrollCoverage | undefined): { company: boolean; branch: boolean; reason: string | null } {
  if (!c || c.mode === 'none') return { company: true, branch: true, reason: null };
  if (c.mode === 'company') return { company: false, branch: false, reason: 'This month already has a run for the whole company. Open it to calculate it again; it can’t also be run by branch.' };
  return { company: false, branch: true, reason: 'This month is run branch by branch, so it can’t also be run for the whole company.' };
}

/** Branches still without a run this month. */
export const branchesLeft = (c: PayrollCoverage | undefined) => (c?.branches ?? []).filter((b) => !b.run && b.employeeCount > 0);

/** "Whole company" or the branch's name. */
export const scopeLabel = (branchName: string | null | undefined) => branchName ?? 'Whole company';
