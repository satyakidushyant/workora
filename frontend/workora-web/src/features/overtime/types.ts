/** Pending covers both stages the API used to have; the server reports pending as 1. */
export const OvertimeStatus = { 1: 'Pending', 3: 'Approved', 4: 'Rejected', 5: 'Cancelled' } as const;
export type OvertimeStatusCode = 1 | 3 | 4 | 5;

export interface OvertimeRequest {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  overtimeDate: string;
  startTime: string;
  endTime: string;
  hours: number;
  reason: string;
  status: OvertimeStatusCode;
  reviewedAt: string | null;
  reviewComments: string | null;
  payrollRunId: number | null;
  paidAmount: number | null;
  createdAt: string;
  canReview: boolean;
  canCancel: boolean;
}

export interface OvertimePage {
  items: OvertimeRequest[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalHours: number;
}

export interface OvertimeQuery {
  pageNumber: number;
  pageSize: number;
  status?: OvertimeStatusCode;
  fromDate?: string;
  toDate?: string;
  searchTerm?: string;
}

export interface OvertimeInput {
  overtimeDate: string;
  startTime: string;
  endTime: string;
  reason: string;
}

/** One approved request in the overtime register. */
export interface OvertimeRegisterLine {
  id: number;
  date: string;
  startTime: string;
  endTime: string;
  hours: number;
  /** What payroll paid; null while it waits for a payroll run. */
  amount: number | null;
  payrollRunId: number | null;
  paidInMonth: number | null;
  paidInYear: number | null;
}

/** An employee's approved overtime in the register's month. */
export interface OvertimeRegisterRow {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  hours: number;
  paidHours: number;
  paidAmount: number;
  awaitingHours: number;
  lines: OvertimeRegisterLine[];
}

/** The company's overtime pay register for a month. */
export interface OvertimeRegister {
  year: number;
  month: number;
  approvedHours: number;
  paidHours: number;
  paidAmount: number;
  awaitingHours: number;
  pendingRequests: number;
  rows: OvertimeRegisterRow[];
}

export interface OvertimeRegisterFile {
  fileName: string;
  contentType: string;
  fileContentBase64: string;
}
