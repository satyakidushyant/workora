import { describe, expect, it } from 'vitest';
import { applyLoanSchema, approveLoanSchema, rejectReasonSchema, settleLoanSchema } from './loan.schema';

describe('loan schemas', () => {
  it('closes a loan early between the payout and today, with a note', () => {
    const s = settleLoanSchema('2026-11-30', '2026-12-07');
    expect(s.safeParse({ kind: 1, settledOn: '2026-12-07', note: 'Paid by transfer' }).success).toBe(true);
    expect(s.safeParse({ kind: 2, settledOn: '2026-11-30', note: 'Waived' }).success).toBe(true);
    expect(s.safeParse({ kind: 1, settledOn: '2026-11-29', note: 'x' }).success).toBe(false);
    expect(s.safeParse({ kind: 1, settledOn: '2026-12-08', note: 'x' }).success).toBe(false);
    expect(s.safeParse({ kind: 1, settledOn: '2026-12-01', note: '  ' }).success).toBe(false);
    expect(s.safeParse({ kind: 3, settledOn: '2026-12-01', note: 'x' }).success).toBe(false);
  });

  it('accepts a valid application', () => {
    expect(applyLoanSchema.safeParse({ loanType: 2, principalAmount: 50000, tenureMonths: 10, reason: 'Medical' }).success).toBe(true);
  });

  it('rejects amounts and tenures out of range', () => {
    // The company's own limits are checked by the API; these are the outer bounds.
    expect(applyLoanSchema.safeParse({ loanType: 2, principalAmount: 2000000, tenureMonths: 72, reason: 'x' }).success).toBe(true);
    expect(applyLoanSchema.safeParse({ loanType: 2, principalAmount: 0, tenureMonths: 10, reason: 'x' }).success).toBe(false);
    expect(applyLoanSchema.safeParse({ loanType: 2, principalAmount: 20000000, tenureMonths: 10, reason: 'x' }).success).toBe(false);
    expect(applyLoanSchema.safeParse({ loanType: 2, principalAmount: 1000, tenureMonths: 121, reason: 'x' }).success).toBe(false);
    expect(applyLoanSchema.safeParse({ loanType: 2, principalAmount: 1000, tenureMonths: 1.5, reason: 'x' }).success).toBe(false);
    expect(applyLoanSchema.safeParse({ loanType: 2, principalAmount: 1000, tenureMonths: 2, reason: '  ' }).success).toBe(false);
  });

  it('needs a payout date and a rejection reason', () => {
    expect(approveLoanSchema.safeParse({ disbursementDate: '' }).success).toBe(false);
    expect(approveLoanSchema.safeParse({ disbursementDate: '2026-01-20' }).success).toBe(true);
    expect(rejectReasonSchema.safeParse({ reason: '' }).success).toBe(false);
  });
});
