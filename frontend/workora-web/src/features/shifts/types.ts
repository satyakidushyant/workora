export interface Shift {
  /** The shift's uuid (FR-AC.17). */
  id: string;
  companyId: string;
  branchId: string | null;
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
  branchId: string | null;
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
  shiftId: string;
  shiftName: string;
  shiftCode: string;
  startTime: string;
  endTime: string;
  spansMidnight: boolean;
  effectiveFrom: string;
  effectiveTo: string | null;
}

/** Where a shift swap stands. */
export const ShiftSwapStatus = { 1: 'With colleague', 2: 'Waiting for HR', 3: 'Approved', 4: 'Declined', 5: 'Rejected', 6: 'Withdrawn' } as const;
export type ShiftSwapStatusCode = keyof typeof ShiftSwapStatus;

/** A shift as shown on a swap; times are "HH:mm:ss". */
export interface ShiftSlot {
  shiftId: string;
  name: string;
  code: string;
  startTime: string;
  endTime: string;
}

export interface ShiftSwap {
  id: number;
  requesterId: number;
  requesterName: string;
  requesterCode: string;
  colleagueId: number;
  colleagueName: string;
  colleagueCode: string;
  swapDate: string;
  requesterShift: ShiftSlot;
  colleagueShift: ShiftSlot;
  reason: string;
  status: ShiftSwapStatusCode;
  requestedAt: string;
  colleagueAnsweredAt: string | null;
  colleagueNote: string | null;
  decidedByName: string | null;
  decidedAt: string | null;
  decisionNote: string | null;
  canAnswer: boolean;
  canApprove: boolean;
  canReject: boolean;
  canCancel: boolean;
}

export interface ShiftSwapList {
  items: ShiftSwap[];
  /** Whether the viewer is HR (approves and rejects). */
  canManage: boolean;
  /** Whether the viewer is an employee who can ask for a swap. */
  canAsk: boolean;
  /** Requests waiting for the viewer's answer or approval. */
  waitingForMe: number;
}

export interface SwapColleague {
  employeeId: number;
  name: string;
  employeeCode: string;
  department: string | null;
  shift: ShiftSlot;
}

/** The viewer's shift on a day and the colleagues on another shift. */
export interface ShiftSwapOptions {
  date: string;
  earliestDate: string;
  latestDate: string;
  canAsk: boolean;
  myShift: ShiftSlot | null;
  colleagues: SwapColleague[];
}

export interface ShiftSwapInput {
  colleagueId: number;
  swapDate: string;
  reason: string;
}

/** What the viewer does with a swap from the list. */
export type SwapAction = 'accept' | 'decline' | 'approve' | 'reject' | 'cancel';


/** One day of a rotation's cycle; no shift means a day off. */
export interface RotationDay { day: number; shiftId: string | null; shiftCode: string | null; shiftName: string | null }

/** A repeating cycle of shifts and days off (FR-20.2, FR-20.4). */
export interface Rotation {
  uuid: string;
  name: string;
  description: string | null;
  cycleDays: number;
  days: RotationDay[];
  /** People on it today or from a later date. */
  employees: number;
  isActive: boolean;
  createdAt: string;
}

export interface RotationInput { name: string; description: string | null; days: (string | null)[] }

/** A person on a rotation. */
export interface RotationMember {
  id: number;
  employeeId: number;
  employeeUuid: string;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  startDate: string;
  /** Cycle day (1-based) worked on the start date. */
  startDay: number;
  endDate: string | null;
  filledUntil: string;
}

export interface RotationAssignInput { employeeIds: number[]; startDate: string; startDay: number }

export type RosterCellKind = 'shift' | 'off' | 'none';

export interface RosterGridCell { date: string; kind: RosterCellKind; shiftId: string | null; shiftCode: string | null; shiftName: string | null }

export interface RosterGridEmployee {
  employeeId: number;
  employeeUuid: string;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  rosterName: string | null;
  cells: RosterGridCell[];
}

/** The month as a grid: one row per employee, one cell per day (FR-20.3). */
export interface RosterGrid {
  year: number;
  month: number;
  days: { date: string; isHoliday: boolean; holidayName: string | null }[];
  employees: RosterGridEmployee[];
}
