import { describe, expect, it } from 'vitest';
import { offCycleSchema, salarySchema, structureSchema } from './payroll.schema';

const comp = (code: string, calculationType: 1 | 2 | 3 | 4 = 1, defaultValue = 10, formula?: string) =>
  ({ name: code, code, type: 1 as const, calculationType, defaultValue, isTaxable: true, formula });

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
    expect(salarySchema.safeParse({ salaryStructureId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', baseSalary: 0, effectiveFrom: '2026-12-01' }).success).toBe(false);
    expect(salarySchema.safeParse({ salaryStructureId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', baseSalary: 30000, effectiveFrom: '' }).success).toBe(false);
    expect(salarySchema.safeParse({ salaryStructureId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', baseSalary: 30000, effectiveFrom: '2026-12-01' }).success).toBe(true);
  });

  it('checks an off-cycle run: month, reason, lines and net pay', () => {
    const asha = '4b3dc240-2f7f-4788-8f5c-1805306d17f3';
    const ravi = '5b3dc240-2f7f-4788-8f5c-1805306d17f3';
    const line = (employeeId: string, type: 1 | 2, amount: number) => ({ employeeId, name: 'Arrears', type, amount });
    expect(offCycleSchema.safeParse({ runId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', reason: 'March arrears', lines: [line(asha, 1, 2000), line(asha, 2, 500)] }).success).toBe(true);
    const empty = offCycleSchema.safeParse({ runId: '', reason: ' ', lines: [] });
    expect(empty.success).toBe(false);
    expect(empty.error!.issues.map((i) => i.path.join('.'))).toEqual(expect.arrayContaining(['runId', 'reason', 'lines']));
    const below = offCycleSchema.safeParse({ runId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', reason: 'Fix', lines: [line(asha, 1, 100), line(ravi, 1, 50), line(asha, 2, 300)] });
    expect(below.error!.issues.map((i) => i.path.join('.'))).toEqual(['lines.2.amount']);
    const bad = offCycleSchema.safeParse({ runId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', reason: 'Fix', lines: [{ employeeId: '', name: '', type: 1, amount: 0 }] });
    expect(bad.error!.issues.map((i) => i.path.join('.'))).toEqual(expect.arrayContaining(['lines.0.employeeId', 'lines.0.name', 'lines.0.amount']));
  });
});

describe('formula lines', () => {
  it('needs a formula on a formula line, of at most 300 characters', () => {
    expect(structureSchema.safeParse({ name: 'S', components: [comp('SPL', 4, 0, 'MAX(0, 50000 - BASIC)')] }).success).toBe(true);
    expect(structureSchema.safeParse({ name: 'S', components: [comp('SPL', 4, 0, '  ')] }).success).toBe(false);
    expect(structureSchema.safeParse({ name: 'S', components: [comp('SPL', 4, 0, '1'.repeat(301))] }).success).toBe(false);
  });

  it('does not cap a formula line or a fixed amount at 100', () => {
    expect(structureSchema.safeParse({ name: 'S', components: [comp('SPL', 4, 500, 'BASIC')] }).success).toBe(true);
    expect(structureSchema.safeParse({ name: 'S', components: [comp('CONV', 1, 1600)] }).success).toBe(true);
  });
});
