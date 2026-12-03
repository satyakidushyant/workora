export interface Shift {
  id: number;
  uuid: string;
  companyId: number;
  branchId: number | null;
  name: string;
  code: string;
  /** "HH:mm:ss" */
  startTime: string;
  /** "HH:mm:ss" */
  endTime: string;
  spansMidnight: boolean;
  gracePeriodMinutes: number;
  breakMinutes: number;
  description: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface ShiftInput {
  name: string;
  code: string;
  startTime: string;
  endTime: string;
  spansMidnight: boolean;
  gracePeriodMinutes: number;
  breakMinutes: number;
  branchId: number | null;
  description: string | null;
}

export interface ShiftQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
}

/** One assignment in the monthly roster. */
export interface RosterRow {
  assignmentId: number;
  employeeId: number;
  employeeUuid: string;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  shiftId: number;
  shiftName: string;
  shiftCode: string;
  startTime: string;
  endTime: string;
  spansMidnight: boolean;
  effectiveFrom: string;
  effectiveTo: string | null;
}
