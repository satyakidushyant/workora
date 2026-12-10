import type { PunchFields } from './punch';

export const AttendanceStatus = { 1: 'Present', 2: 'Late', 3: 'Half day', 4: 'Absent', 5: 'On leave', 6: 'Holiday', 7: 'Weekly off' } as const;
export type AttendanceStatusCode = keyof typeof AttendanceStatus;
/** Statuses that mean the employee worked and therefore need a check-in time. */
export const WorkedStatuses: AttendanceStatusCode[] = [1, 2, 3];

export const CorrectionStatus = { 1: 'Pending', 2: 'Approved', 3: 'Rejected', 4: 'Waiting for HR', 5: 'Withdrawn' } as const;
export type CorrectionStatusCode = keyof typeof CorrectionStatus;

export interface DailyRow extends PunchFields {
  employeeId: number;
  employeeUuid: string;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  shiftName: string | null;
  recordId: number | null;
  checkInTime: string | null;
  checkOutTime: string | null;
  workingHours: number;
  overtimeHours: number;
  /** Minutes late past the shift's grace period; 0 when on time or without a shift. */
  lateMinutes: number;
  /** Minutes before the shift end the person left; 0 when they stayed. */
  earlyExitMinutes: number;
  status: AttendanceStatusCode | null;
  remarks: string | null;
}

export interface DailyQuery {
  date: string;
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  departmentId?: number;
}

export interface LiveStatus {
  presentCount: number;
  absentCount: number;
  lateCount: number;
  onLeaveCount: number;
  totalHeadcount: number;
}

export interface AttendanceRecord extends PunchFields {
  id: number;
  uuid: string;
  employeeId: number;
  attendanceDate: string;
  checkInTime: string | null;
  checkOutTime: string | null;
  status: AttendanceStatusCode;
  workingHours: number;
  overtimeHours: number;
  shiftId: number | null;
  shiftName: string | null;
  remarks: string | null;
}

export interface AttendanceSummary {
  employeeId: number;
  month: number;
  year: number;
  presentDays: number;
  lateDays: number;
  halfDays: number;
  absentDays: number;
  leaveDays: number;
  holidaysCount: number;
  totalHoursWorked: number;
  totalOvertimeHours: number;
}

export interface Correction {
  id: number;
  uuid: string;
  attendanceRecordId: number;
  employeeId: number;
  employeeName: string | null;
  employeeCode: string | null;
  attendanceDate: string;
  originalCheckInTime: string | null;
  originalCheckOutTime: string | null;
  requestedCheckInTime: string | null;
  requestedCheckOutTime: string | null;
  reason: string;
  status: CorrectionStatusCode;
  approverRemarks: string | null;
  /** The manager who approved first, when HR confirms corrections. */
  managerEmployeeId: number | null;
  managerApprovedAt: string | null;
  managerRemarks: string | null;
  /** Whether the viewer can approve or reject it now. */
  canDecide: boolean;
  createdAt: string;
}

export interface CorrectionQuery {
  pageNumber: number;
  pageSize: number;
  status?: CorrectionStatusCode;
  /** Only the requests the viewer can decide now. */
  awaitingMe?: boolean;
}

export interface MarkInput {
  employeeId: number;
  date: string;
  status: AttendanceStatusCode;
  checkInTime: string | null;
  checkOutTime: string | null;
  remarks: string | null;
}
