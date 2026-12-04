import { z } from 'zod';
import { LoanMessages } from '@/features/loans/messages';

export const applyLoanSchema = z.object({
  loanType: z.union([z.literal(1), z.literal(2), z.literal(3)]),
  principalAmount: z.number({ error: LoanMessages.EnterAmountYouNeed }).positive(LoanMessages.EnterAmountYouNeed).max(10000000, LoanMessages.MostYouCanAskFor),
  tenureMonths: z.number({ error: LoanMessages.EnterNumberOfMonths }).int(LoanMessages.WholeMonthsOnly).min(1, LoanMessages.RepayOver1To120).max(120, LoanMessages.RepayOver1To120),
  reason: z.string().trim().min(1, LoanMessages.SayWhatLoanIsFor).max(500),
});
export type ApplyLoanForm = z.infer<typeof applyLoanSchema>;

export const approveLoanSchema = z.object({
  disbursementDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, LoanMessages.PickPayoutDate),
});
export type ApproveLoanForm = z.infer<typeof approveLoanSchema>;

export const rejectReasonSchema = z.object({
  reason: z.string().trim().min(1, LoanMessages.GiveReason).max(500),
});
export type RejectReasonForm = z.infer<typeof rejectReasonSchema>;
