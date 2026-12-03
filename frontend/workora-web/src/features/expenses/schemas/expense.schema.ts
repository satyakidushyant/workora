import { z } from 'zod';

export const submitExpenseSchema = z.object({
  category: z.number({ error: 'Pick a category' }).int().min(1, 'Pick a category').max(7, 'Pick a category'),
  expenseDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Enter the date of the expense'),
  amount: z.number({ error: 'Enter the amount' }).positive('Enter the amount').max(500000, 'A claim can be at most 5,00,000'),
  merchantName: z.string().trim().max(150).optional(),
  description: z.string().trim().min(1, 'Say what it was for').max(500),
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
