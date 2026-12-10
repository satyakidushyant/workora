export const ExpenseCategory = {
  1: 'Travel', 2: 'Lodging', 3: 'Meals', 4: 'Client meeting', 5: 'Fuel', 6: 'Stationery', 7: 'Other',
} as const;
export type ExpenseCategoryCode = 1 | 2 | 3 | 4 | 5 | 6 | 7;

export const ExpenseStatus = {
  1: 'Submitted', 2: 'Manager approved', 3: 'Approved for payment', 4: 'Reimbursed', 5: 'Rejected', 6: 'Withdrawn',
} as const;
export type ExpenseStatusCode = 1 | 2 | 3 | 4 | 5 | 6;

export interface ExpenseClaim {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  category: ExpenseCategoryCode;
  expenseDate: string;
  amount: number;
  merchantName: string | null;
  description: string;
  hasReceipt: boolean;
  receiptFileName: string | null;
  status: ExpenseStatusCode;
  managerApprovedAt: string | null;
  financeApprovedAt: string | null;
  rejectionReason: string | null;
  payrollRunId: number | null;
  createdAt: string;
  canManagerApprove: boolean;
  canFinanceApprove: boolean;
  canReject: boolean;
}

export interface ExpenseQuery {
  pageNumber: number;
  pageSize: number;
  status?: ExpenseStatusCode;
  category?: ExpenseCategoryCode;
  searchTerm?: string;
}

export interface ExpenseSubmission {
  category: ExpenseCategoryCode;
  expenseDate: string;
  amount: number;
  merchantName?: string;
  description: string;
  receipt?: File | null;
}
