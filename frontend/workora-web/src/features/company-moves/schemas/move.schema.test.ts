import { describe, expect, it } from 'vitest';
import { moveSchema } from './move.schema';

const ok = { targetCompanyId: '00000000-0000-0000-0000-000000000004', moveDate: '2026-07-01', departmentId: '00000000-0000-0000-0000-000000000021', designationId: '00000000-0000-0000-0000-000000000031', branchId: '00000000-0000-0000-0000-000000000041', managerId: null,
  salaryStructureId: null, baseSalary: null, reason: 'Joining the Beta team' };

describe('moveSchema', () => {
  it('accepts a move with or without a salary', () => {
    expect(moveSchema.safeParse(ok).success).toBe(true);
    expect(moveSchema.safeParse({ ...ok, salaryStructureId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', baseSalary: 42000 }).success).toBe(true);
  });
  it('needs a placement and a reason, and the salary in full or not at all', () => {
    expect(moveSchema.safeParse({ ...ok, targetCompanyId: '' }).success).toBe(false);
    expect(moveSchema.safeParse({ ...ok, targetCompanyId: 4 }).success).toBe(false);
    expect(moveSchema.safeParse({ ...ok, branchId: undefined }).success).toBe(false);
    expect(moveSchema.safeParse({ ...ok, reason: ' ' }).success).toBe(false);
    expect(moveSchema.safeParse({ ...ok, salaryStructureId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3' }).success).toBe(false);
    expect(moveSchema.safeParse({ ...ok, salaryStructureId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', baseSalary: -1 }).success).toBe(false);
  });
});
