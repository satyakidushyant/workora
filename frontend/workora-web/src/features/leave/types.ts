/** Leave request statuses (backend LeaveRequestStatus). */
export const LeaveStatus = {
  1: 'Waiting for manager',
  2: 'Waiting for HR',
  3: 'Approved',
  4: 'Rejected',
  5: 'Cancelled',
} as const;
export type LeaveStatusCode = keyof typeof LeaveStatus;

export const isPending = (s: LeaveStatusCode) => s === 1 || s === 2;

export interface LeaveType {
  id: number;
  uuid: string;
  companyId: number;
  name: string;
  code: string;
  annualQuota: number;
  requiresHrApproval: boolean;
  allowNegativeBalance: boolean;
  /** False for unpaid leave (loss of pay): payroll deducts its working days. */
  isPaid: boolean;
  /** 1: the whole quota at the start of the year; 2: a twelfth at the start of each month. */
  accrualMethod: LeaveAccrualMethodCode;
  /** Most unused days carried into the next year (0: none). */
  carryForwardLimit: number;
  description: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface LeaveTypeInput {
  name: string;
  code: string;
  annualQuota: number;
  requiresHrApproval: boolean;
  allowNegativeBalance: boolean;
  isPaid: boolean;
  accrualMethod: LeaveAccrualMethodCode;
  carryForwardLimit: number;
  description: string | null;
}

export interface LeaveApproval {
  id: number;
  approverEmployeeId: number;
  approverRole: string;
  status: string;
  comments: string | null;
  actionDate: string;
}

export interface LeaveRequest {
  id: number;
  uuid: string;
  employeeId: number;
  employeeName: string | null;
  employeeCode: string | null;
  leaveTypeId: number;
  leaveTypeName: string | null;
  startDate: string;
  endDate: string;
  daysCount: number;
  status: LeaveStatusCode;
  reason: string;
  approvals: LeaveApproval[];
  createdAt: string;
}

export interface LeaveBalance {
  /** 0 when nothing is stored yet and the annual quota applies. */
  id: number;
  employeeId: number;
  leaveTypeId: number;
  leaveTypeName: string;
  leaveTypeCode: string;
  year: number;
  allocatedDays: number;
  usedDays: number;
  pendingDays: number;
  availableDays: number;
  /** Unused days brought from last year (included in the days given). */
  carriedForwardDays: number;
}

export interface LeaveCalendarItem {
  leaveRequestId: number;
  employeeId: number;
  employeeName: string;
  leaveTypeName: string;
  startDate: string;
  endDate: string;
  daysCount: number;
  status: LeaveStatusCode;
}

export interface LeaveRequestQuery {
  pageNumber: number;
  pageSize: number;
  status?: LeaveStatusCode;
  employeeId?: number;
  fromDate?: string;
  toDate?: string;
}

export interface ApplyLeaveInput {
  leaveTypeId: number;
  startDate: string;
  endDate: string;
  reason: string;
  halfDay: boolean;
  /** Set only when HR applies for someone else. */
  employeeId?: number | null;
}

export type LeaveAccrualMethodCode = 1 | 2;

/** What a leave accrual run did. */
export interface LeaveAccrualResult {
  year: number;
  balancesCredited: number;
  daysCredited: number;
  balancesCarried: number;
  daysCarried: number;
}
