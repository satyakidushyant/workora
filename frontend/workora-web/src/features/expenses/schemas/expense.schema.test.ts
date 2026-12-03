import { describe, expect, it } from 'vitest';
import { expenseDateProblem, submitExpenseSchema } from './expense.schema';

describe('expense schema', () => {
  it('accepts a valid claim', () => {
    expect(submitExpenseSchema.safeParse({ category: 1, expenseDate: '2026-11-02', amount: 450, description: 'Taxi' }).success).toBe(true);
  });

  it('rejects a missing amount, description or bad category', () => {
    expect(submitExpenseSchema.safeParse({ category: 1, expenseDate: '2026-11-02', amount: 0, description: 'Taxi' }).success).toBe(false);
    expect(submitExpenseSchema.safeParse({ category: 1, expenseDate: '2026-11-02', amount: 10, description: ' ' }).success).toBe(false);
    expect(submitExpenseSchema.safeParse({ category: 9, expenseDate: '2026-11-02', amount: 10, description: 'x' }).success).toBe(false);
  });

  it('checks the expense date', () => {
    expect(expenseDateProblem('2026-12-04', '2026-12-03')).toMatch(/future/);
    expect(expenseDateProblem('2025-12-02', '2026-12-03')).toMatch(/within a year/);
    expect(expenseDateProblem('2026-12-03', '2026-12-03')).toBeNull();
  });
});
