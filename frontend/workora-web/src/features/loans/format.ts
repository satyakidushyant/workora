import type { BadgeTone } from '@workora/shared/components/ui/badge';
import { LoanClosureKind, type Loan, type LoanStatusCode } from './types';

export function loanTone(status: LoanStatusCode): BadgeTone {
  return status === 1 || status === 6 ? 'warning' : status === 2 ? 'info' : status === 3 ? 'success' : status === 5 ? 'neutral' : 'danger';
}

/** Equal monthly instalments, the last one taking the rounding (as the server builds the schedule). */
export function estimateInstalments(principal: number, months: number): { emi: number; last: number } | null {
  if (!(principal > 0) || !Number.isInteger(months) || months < 1) return null;
  const emi = Math.round((principal / months) * 100) / 100;
  const last = Math.round((principal - emi * (months - 1)) * 100) / 100;
  return { emi, last };
}

/** The month the first instalment falls due: the month after the payout. */
export function firstDueMonth(payoutDate: string): string {
  const [y, m] = payoutDate.split('-').map(Number);
  const next = new Date(Date.UTC(y ?? 1970, m ?? 1, 1));
  return next.toLocaleDateString('en-IN', { month: 'long', year: 'numeric', timeZone: 'UTC' });
}

/** How a closed-early loan ended, e.g. "Paid off" or "Written off"; null for a loan that ran its course or is open. */
export function closureLabel(loan: Pick<Loan, 'status' | 'closureKind'>): string | null {
  return loan.status === 3 && loan.closureKind ? LoanClosureKind[loan.closureKind] : null;
}

/** Share of the loan repaid, 0–100. */
export function repaidPercent(principal: number, repaid: number): number {
  if (principal <= 0) return 0;
  return Math.min(100, Math.round((repaid / principal) * 100));
}
