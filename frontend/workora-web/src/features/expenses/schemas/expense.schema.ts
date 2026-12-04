import { z } from 'zod';
import { ExpenseMessages } from '@/features/expenses/messages';

export const submitExpenseSchema = z.object({
  category: z.number({ error: ExpenseMessages.PickCategory }).int().min(1, ExpenseMessages.PickCategory).max(7, ExpenseMessages.PickCategory),
  expenseDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, ExpenseMessages.EnterDateOfExpense),
  amount: z.number({ error: ExpenseMessages.EnterAmount }).positive(ExpenseMessages.EnterAmount).max(10000000, ExpenseMessages.ClaimCanBeAtMost),
  merchantName: z.string().trim().max(150).optional(),
  description: z.string().trim().min(1, ExpenseMessages.SayWhatItWasFor).max(500),
});
export type SubmitExpenseForm = z.infer<typeof submitExpenseSchema>;

/** The date must be today or earlier, and within the last year. */
export function expenseDateProblem(date: string, today: string): string | null {
  if (date > today) return 'The date cannot be in the future';
  const [y, m, d] = today.split('-').map(Number);
  const yearAgo = new Date(Date.UTC((y ?? 1970) - 1, (m ?? 1) - 1, d ?? 1)).toISOString().slice(0, 10);
  if (date < yearAgo) return 'Claims must be made within a year';
  return null;
}
