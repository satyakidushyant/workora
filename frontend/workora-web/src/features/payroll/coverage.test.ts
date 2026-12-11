import { describe, expect, it } from 'vitest';
import { branchesLeft, scopeChoices, scopeLabel } from './coverage';
import type { PayrollCoverage } from './types';

const base: PayrollCoverage = { year: 2026, month: 12, mode: 'none', companyRun: null, employeesWithoutBranch: 0,
  branches: [{ branchId: 'b-1', branchName: 'Pune', employeeCount: 4, run: null }, { branchId: 'b-2', branchName: 'Mumbai', employeeCount: 3, run: { runId: 9, uuid: 'u', status: 2 } }, { branchId: 'b-3', branchName: 'Empty', employeeCount: 0, run: null }] };

describe('payroll coverage', () => {
  it('offers both before anything runs', () => {
    expect(scopeChoices(base)).toEqual({ company: true, branch: true, reason: null });
  });
  it('never mixes company and branch runs in one month', () => {
    expect(scopeChoices({ ...base, mode: 'company' })).toMatchObject({ company: false, branch: false });
    expect(scopeChoices({ ...base, mode: 'branches' })).toMatchObject({ company: false, branch: true });
  });
  it('lists branches still to run, skipping empty ones', () => {
    expect(branchesLeft(base).map((b) => b.branchName)).toEqual(['Pune']);
    expect(scopeLabel(null)).toBe('Whole company');
    expect(scopeLabel('Pune')).toBe('Pune');
  });
});
