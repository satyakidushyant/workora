import { describe, expect, it } from 'vitest';
import { primaryRole, roleLabel } from './roles';

describe('role badge', () => {
  it('shows the most senior built-in role and lists the rest', () => {
    const r = primaryRole(['Employee', 'Manager', 'HRAdmin']);
    expect(r?.label).toBe('HR admin');
    expect(r?.others).toEqual(['Employee', 'Manager']);
    expect(primaryRole(['TenantAdmin', 'Employee'])?.label).toBe('Owner');
  });

  it('shows a custom role by its own name when there is no built-in one', () => {
    const r = primaryRole(['Payroll clerk', 'Recruiter']);
    expect(r?.label).toBe('Payroll clerk');
    expect(r?.className).toContain('teal');
    expect(r?.others).toEqual(['Recruiter']);
    expect(primaryRole(['Recruiter', 'Employee'])?.label).toBe('Employee');
  });

  it('shows nothing without roles and names built-in roles plainly', () => {
    expect(primaryRole([])).toBeNull();
    expect(roleLabel('FinanceManager')).toBe('Finance');
    expect(roleLabel('SuperAdmin')).toBe('Super admin');
  });
});
