export const LoanType = { 1: 'Salary advance', 2: 'Personal loan', 3: 'Emergency loan' } as const;
export type LoanTypeCode = 1 | 2 | 3;

export const LoanStatus = { 1: 'Pending', 2: 'Active', 3: 'Closed', 4: 'Rejected' } as const;
export type LoanStatusCode = 1 | 2 | 3 | 4;

export interface LoanInstalment {
  installmentNumber: number;
  dueDate: string;
  amount: number;
  isPaid: boolean;
  paidAt: string | null;
  payrollRunId: number | null;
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
  schedule: LoanInstalment[];
}

export interface LoanQuery {
  pageNumber: number;
  pageSize: number;
  status?: LoanStatusCode;
  searchTerm?: string;
}

export interface LoanApplication {
  loanType: LoanTypeCode;
  principalAmount: number;
  tenureMonths: number;
  reason: string;
}
