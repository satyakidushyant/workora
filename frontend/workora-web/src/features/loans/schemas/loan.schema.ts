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

/** Closing an active loan early: the day is between the payout and today. */
export function settleLoanSchema(payout: string, today: string) {
  return z.object({
    kind: z.union([z.literal(1), z.literal(2)], { error: LoanMessages.ChooseHowClosed }),
    settledOn: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, LoanMessages.PickSettledDate)
      .refine((d) => d >= payout, LoanMessages.NotBeforePayout)
      .refine((d) => d <= today, LoanMessages.NotAfterToday),
    note: z.string().trim().min(1, LoanMessages.SayHowSettled).max(500),
  });
}
export type SettleLoanForm = z.infer<ReturnType<typeof settleLoanSchema>>;

export const rejectReasonSchema = z.object({
  reason: z.string().trim().min(1, LoanMessages.GiveReason).max(500),
});
export type RejectReasonForm = z.infer<typeof rejectReasonSchema>;

/** HR's optional note when sending a request to finance. */
export const forwardLoanSchema = z.object({
  note: z.string().trim().max(500, LoanMessages.KeepNoteShort),
});
export type ForwardLoanForm = z.infer<typeof forwardLoanSchema>;
