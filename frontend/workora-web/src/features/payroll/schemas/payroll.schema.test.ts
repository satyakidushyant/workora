import { describe, expect, it } from 'vitest';
import { salarySchema, structureSchema } from './payroll.schema';

const comp = (code: string, calculationType: 1 | 2 | 3 = 1, defaultValue = 10) =>
  ({ name: code, code, type: 1 as const, calculationType, defaultValue, isTaxable: true });

describe('payroll schemas', () => {
  it('accepts a basic-only structure', () => {
    expect(structureSchema.safeParse({ name: 'Staff', components: [] }).success).toBe(true);
  });

  it('refuses BASIC, duplicate codes and percentages over 100', () => {
    expect(structureSchema.safeParse({ name: 'S', components: [comp('BASIC')] }).success).toBe(false);
    const dup = structureSchema.safeParse({ name: 'S', components: [comp('HRA'), comp('hra')] });
    expect(dup.success).toBe(false);
    expect(dup.error?.issues[0]?.path).toEqual(['components', 1, 'code']);
    expect(structureSchema.safeParse({ name: 'S', components: [comp('HRA', 2, 101)] }).success).toBe(false);
    expect(structureSchema.safeParse({ name: 'S', components: [comp('CONV', 1, 5000)] }).success).toBe(true);
  });

  it('needs a positive basic and a start date', () => {
    expect(salarySchema.safeParse({ salaryStructureId: 1, baseSalary: 0, effectiveFrom: '2026-12-01' }).success).toBe(false);
    expect(salarySchema.safeParse({ salaryStructureId: 1, baseSalary: 30000, effectiveFrom: '' }).success).toBe(false);
    expect(salarySchema.safeParse({ salaryStructureId: 1, baseSalary: 30000, effectiveFrom: '2026-12-01' }).success).toBe(true);
  });
});
