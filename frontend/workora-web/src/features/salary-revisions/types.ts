/** 1 waiting for HR, 2 waiting for finance, 3 approved, 4 rejected, 5 withdrawn. */
export type SalaryRevisionStatusCode = 1 | 2 | 3 | 4 | 5;

/** 1 a percentage of the current basic, 2 an amount added to it (negative to reduce it). */
export type SalaryRevisionKind = 1 | 2;

export interface SalaryRevision {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  kind: SalaryRevisionKind;
  value: number;
  currentSalary: number;
  newSalary: number;
  change: number;
  changePercent: number;
  currentStructureName: string;
  newStructureName: string | null;
  effectiveFrom: string;
  reason: string;
  status: SalaryRevisionStatusCode;
  proposedByName: string;
  proposedAt: string;
  hrReviewedByName: string | null;
  hrReviewedAt: string | null;
  hrNote: string | null;
  decidedByName: string | null;
  decidedAt: string | null;
  decisionNote: string | null;
  canForward: boolean;
  canApprove: boolean;
  canReject: boolean;
  canCancel: boolean;
}

export interface SalaryRevisionList {
  items: SalaryRevision[];
  canSeeAll: boolean;
  canReview: boolean;
  canApprove: boolean;
  waitingForHr: number;
  waitingForFinance: number;
}

export interface SalaryRevisionCandidate {
  employeeId: number;
  employeeCode: string;
  name: string;
  departmentName: string | null;
  currentSalary: number | null;
  structureId: number | null;
  structureName: string | null;
  hasOpenRevision: boolean;
}

export interface SalaryRevisionOptions {
  employees: SalaryRevisionCandidate[];
  structures: { id: number; name: string }[];
  /** The first day after the last paid month; null when no payroll is approved yet. */
  earliestDate: string | null;
  lastPaidMonth: string | null;
}

export interface ProposeSalaryRevisionInput {
  employeeId: number;
  kind: SalaryRevisionKind;
  value: number;
  effectiveFrom: string;
  reason: string;
  newStructureId?: number | null;
}
