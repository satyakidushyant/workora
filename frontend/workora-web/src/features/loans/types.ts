export const LoanType = { 1: 'Salary advance', 2: 'Personal loan', 3: 'Emergency loan' } as const;
export type LoanTypeCode = 1 | 2 | 3;

export const LoanStatus = {
  1: 'Waiting for HR', 6: 'Waiting for finance', 2: 'Active', 3: 'Closed', 4: 'Rejected', 5: 'Withdrawn',
} as const;
export type LoanStatusCode = 1 | 2 | 3 | 4 | 5 | 6;
/** Statuses in the order a request moves through them (for filters). */
export const LoanStatusOrder: LoanStatusCode[] = [1, 6, 2, 3, 4, 5];

/** True while a request waits for HR or finance. */
export const isAwaitingDecision = (status: LoanStatusCode) => status === 1 || status === 6;

/** How a loan was closed before its schedule ran out. */
export const LoanClosureKind = { 1: 'Paid off', 2: 'Written off' } as const;
export type LoanClosureKindCode = 1 | 2;

export interface LoanInstalment {
  installmentNumber: number;
  dueDate: string;
  amount: number;
  isPaid: boolean;
  paidAt: string | null;
  payrollRunId: number | null;
  /** Set when the loan was closed early before this instalment was recovered. */
  settledOn: string | null;
}

export interface Loan {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  loanType: LoanTypeCode;
  principalAmount: number;
  tenureMonths: number;
  monthlyEmi: number;
  totalRepaid: number;
  remainingBalance: number;
  disbursementDate: string;
  status: LoanStatusCode;
  reason: string;
  rejectionReason: string | null;
  approvedAt: string | null;
  createdAt: string;
  paidInstalments: number;
  nextDueDate: string | null;
  nextDueAmount: number | null;
  /** What was left when the loan was closed early. */
  settledAmount: number;
  closureKind: LoanClosureKindCode | null;
  closedOn: string | null;
  closureNote: string | null;
  /** When HR checked it and sent it to finance. */
  hrReviewedAt: string | null;
  /** HR's note for finance. */
  hrNote: string | null;
  schedule: LoanInstalment[];
}

export interface LoanQuery {
  pageNumber: number;
  pageSize: number;
  status?: LoanStatusCode;
  searchTerm?: string;
}

export interface LoanSettlement {
  kind: LoanClosureKindCode;
  settledOn: string;
  note: string;
}

export interface LoanApplication {
  loanType: LoanTypeCode;
  principalAmount: number;
  tenureMonths: number;
  reason: string;
}
