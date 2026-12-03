import { z } from 'zod';

export const applyLoanSchema = z.object({
  loanType: z.union([z.literal(1), z.literal(2), z.literal(3)]),
  principalAmount: z.number({ error: 'Enter the amount you need' }).positive('Enter the amount you need').max(1000000, 'The most you can ask for is 10,00,000'),
  tenureMonths: z.number({ error: 'Enter the number of months' }).int('Whole months only').min(1, 'Repay over 1 to 60 months').max(60, 'Repay over 1 to 60 months'),
  reason: z.string().trim().min(1, 'Say what the loan is for').max(500),
});
export type ApplyLoanForm = z.infer<typeof applyLoanSchema>;

export const approveLoanSchema = z.object({
  disbursementDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Pick the payout date'),
});
export type ApproveLoanForm = z.infer<typeof approveLoanSchema>;

export const rejectReasonSchema = z.object({
  reason: z.string().trim().min(1, 'Give a reason').max(500),
});
export type RejectReasonForm = z.infer<typeof rejectReasonSchema>;
