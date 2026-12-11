import { describe, expect, it } from 'vitest';
import { EmployeeMessages } from '@/features/employees/messages';
import { employeeSchema } from './employee.schema';

const valid = {
  firstName: 'Asha', lastName: 'Rao', email: 'asha@globex.test', phone: '', nationalId: 'ABCD1234',
  dateOfBirth: '1995-04-01', gender: 2, maritalStatus: 1, hireDate: '2026-01-05',
  departmentId: '00000000-0000-0000-0000-000000000001', designationId: '00000000-0000-0000-0000-000000000002', branchId: '00000000-0000-0000-0000-000000000003', employmentType: 1, managerId: null, address: '',
};

describe('employeeSchema national ID', () => {
  it('accepts an ID of 4 characters or more', () => {
    expect(employeeSchema.safeParse({ ...valid, nationalId: 'AB12' }).success).toBe(true);
  });

  it('refuses a shorter ID and says how long it must be', () => {
    const result = employeeSchema.safeParse({ ...valid, nationalId: 'IND' });
    expect(result.success).toBe(false);
    expect(result.error?.issues.find((i) => i.path[0] === 'nationalId')?.message).toBe(EmployeeMessages.EnterNationalID);
    expect(EmployeeMessages.EnterNationalID).toContain('at least 4 characters');
  });
});
