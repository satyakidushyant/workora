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
