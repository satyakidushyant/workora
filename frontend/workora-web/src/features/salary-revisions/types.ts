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
  /** What the revision adds to months already paid at the old salary, oldest first. */
  arrears: SalaryArrear[];
  arrearsTotal: number;
}

/** A month paid at the old salary and what the revision adds to it; paid by the next payroll. */
export interface SalaryArrear {
  periodYear: number;
  periodMonth: number;
  /** "June 2026". */
  month: string;
  paidDays: number;
  paidGross: number;
  revisedGross: number;
  amount: number;
  /** The payroll run that paid it; null while owed. */
  payrollRunId: number | null;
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
  /** The earliest day a revision may start (a raise reaches back 12 months); null when no payroll is approved yet. */
  earliestDate: string | null;
  lastPaidMonth: string | null;
  /** A raise dated before this day is paid back as arrears; a cut cannot start before it. */
  arrearsBefore: string | null;
}

export interface ProposeSalaryRevisionInput {
  employeeId: number;
  kind: SalaryRevisionKind;
  value: number;
  effectiveFrom: string;
  reason: string;
  newStructureId?: number | null;
}
