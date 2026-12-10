import { describe, expect, it } from 'vitest';
import { expenseStage, expenseTone, receiptProblem } from './format';

describe('expense format', () => {
  it('checks receipt files', () => {
    expect(receiptProblem(null)).toBeNull();
    expect(receiptProblem({ name: 'bill.PDF', size: 1000 })).toBeNull();
    expect(receiptProblem({ name: 'bill.exe', size: 1000 })).toMatch(/PDF/);
    expect(receiptProblem({ name: 'bill.png', size: 0 })).toMatch(/empty/);
    expect(receiptProblem({ name: 'bill.png', size: 6 * 1024 * 1024 })).toMatch(/5 MB/);
  });

  it('describes the stage and tone', () => {
    expect(expenseStage(3)).toMatch(/next payroll/);
    expect(expenseTone(4)).toBe('success');
    expect(expenseTone(5)).toBe('danger');
    expect(expenseTone(6)).toBe('neutral');
    expect(expenseStage(6)).toBe('Withdrawn by you');
  });
});
