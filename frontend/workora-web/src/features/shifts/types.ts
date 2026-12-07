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
  /** Hours from check-in to check-out below which the day counts as absent; null when not applied. */
  halfDayHours: number | null;
  /** Hours from check-in to check-out below which the day counts as a half day; null when not applied. */
  fullDayHours: number | null;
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
  halfDayHours: number | null;
  fullDayHours: number | null;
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
