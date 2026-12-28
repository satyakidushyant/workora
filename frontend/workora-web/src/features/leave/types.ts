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
  companyId: string;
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
  /** Whether unused days can be paid out on request. */
  isEncashable: boolean;
  /** Most days an employee may encash in a year. */
  encashMaxDaysPerYear: number;
  /** Days that must stay in the balance after encashing. */
  encashMinBalance: number;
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
  isEncashable: boolean;
  encashMaxDaysPerYear: number;
  encashMinBalance: number;
  description: string | null;
}

export interface LeaveApproval {
  id: number;
  approverEmployeeId: string;
  approverRole: string;
  status: string;
  comments: string | null;
  actionDate: string;
}

export interface LeaveRequest {
  id: number;
  uuid: string;
  employeeId: string;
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
  /** Whether you may approve or reject it now (request list only). */
  canDecide: boolean;
  /** Whether you may cancel it for the employee (request list only). */
  canCancel: boolean;
}

export interface LeaveBalance {
  /** 0 when nothing is stored yet and the annual quota applies. */
  id: number;
  employeeId: string;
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
  /** Days paid out instead of taken (part of the used days). */
  encashedDays: number;
  /** "2026", or "2026-27" when the company's leave years follow its financial year. */
  yearName: string;
  /** The month (1-12) the company's leave years start in. */
  yearStartMonth: number;
}

/** Which leave year to show: a year (the one it starts in), 0 for the current one, or a day (yyyy-MM-dd) it contains. */
export type LeaveYearPick = number | string;

export interface LeaveCalendarItem {
  leaveRequestId: number;
  employeeId: string;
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
  employeeId?: string;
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
  employeeId?: string | null;
}

export type LeaveAccrualMethodCode = 1 | 2;

/** Leave encashment statuses (backend LeaveEncashmentStatus). */
export const EncashmentStatus = { 1: 'Waiting for HR', 2: 'Approved', 3: 'Rejected', 4: 'Withdrawn' } as const;
export type EncashmentStatusCode = 1 | 2 | 3 | 4;
export type EncashmentAction = 'approve' | 'reject' | 'cancel';

export interface LeaveEncashment {
  id: number;
  employeeId: string;
  employeeName: string;
  employeeCode: string;
  leaveTypeId: number;
  leaveTypeName: string;
  leaveTypeCode: string;
  year: number;
  /** "2026", or "2026-27" when leave years follow the financial year. */
  yearName?: string | null;
  days: number;
  reason: string | null;
  status: EncashmentStatusCode;
  requestedAt: string;
  decidedByName: string | null;
  decidedAt: string | null;
  decisionNote: string | null;
  /** The payroll run that paid it, once paid. */
  payrollRunId: number | null;
  paidAmount: number | null;
  canApprove: boolean;
  canReject: boolean;
  canCancel: boolean;
}

export interface LeaveEncashmentList {
  items: LeaveEncashment[];
  /** HR: sees and decides the company's requests. */
  canManage: boolean;
  /** The caller is an employee of this company. */
  canAsk: boolean;
  waitingForMe: number;
}

export interface EncashableLeave {
  leaveTypeId: number;
  name: string;
  code: string;
  availableDays: number;
  minBalance: number;
  maxDaysPerYear: number;
  usedThisYear: number;
  /** Days that can be asked for now. */
  maxNow: number;
  hasPending: boolean;
}

export interface LeaveEncashmentOptions {
  canAsk: boolean;
  year: number;
  yearName?: string | null;
  /** What one day pays at the current basic salary; null without a salary. */
  perDay: number | null;
  types: EncashableLeave[];
}

/** What a leave accrual run did. */
export interface LeaveAccrualResult {
  year: number;
  balancesCredited: number;
  daysCredited: number;
  balancesCarried: number;
  daysCarried: number;
}
