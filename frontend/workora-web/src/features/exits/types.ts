/** 1 resignation, 2 termination. */
export type ExitType = 1 | 2;

/** 1 waiting for HR, 2 in clearance, 3 completed, 4 withdrawn. */
export type ExitStatusCode = 1 | 2 | 3 | 4;

/** 1 manager, 2 IT, 3 finance, 4 HR. */
export type ExitArea = 1 | 2 | 3 | 4;

export interface ExitItem {
  id: number;
  area: ExitArea;
  title: string;
  isDone: boolean;
  doneByName: string | null;
  doneAt: string | null;
  note: string | null;
  canTick: boolean;
}

export interface ExitAsset {
  assetId: number;
  name: string;
  assetTag: string;
  category: string;
  assignedDate: string;
}

export interface EmployeeExit {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  type: ExitType;
  status: ExitStatusCode;
  requestedLastDay: string;
  lastWorkingDay: string;
  reason: string;
  submittedByName: string;
  submittedAt: string;
  acceptedByName: string | null;
  acceptedAt: string | null;
  hrNote: string | null;
  closedByName: string | null;
  closedAt: string | null;
  items: ExitItem[];
  stepsDone: number;
  assetsOut: ExitAsset[];
  canAccept: boolean;
  canWithdraw: boolean;
  canComplete: boolean;
  /** Why it cannot be completed yet, while in clearance. */
  completeBlockedBy: string | null;
}

export interface ExitList {
  items: EmployeeExit[];
  canManage: boolean;
  submitted: number;
  inClearance: number;
}

export interface ExitCandidate {
  employeeId: number;
  employeeCode: string;
  name: string;
  departmentName: string | null;
  hasOpenExit: boolean;
}

export interface MyExit {
  exit: EmployeeExit | null;
  canResign: boolean;
  canWithdraw: boolean;
}

export interface StartExitInput {
  employeeId: number;
  type: ExitType;
  lastWorkingDay: string;
  reason: string;
}
