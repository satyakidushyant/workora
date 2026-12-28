export interface MoveChoice {
  id: number;
  name: string;
}

/** A department, branch or manager to choose, by uuid (FR-AC.17). */
export interface MoveRef {
  id: string;
  name: string;
}

export interface MoveTarget {
  companyId: string;
  name: string;
  code: string;
  lastPaidMonth: string | null;
  earliestDate: string;
  departments: MoveRef[];
  designations: { id: string; title: string; departmentId: string }[];
  branches: MoveRef[];
  managers: MoveRef[];
  structures: MoveChoice[];
}

export interface CompanyMoveOptions {
  employeeId: string;
  employeeName: string;
  companyName: string;
  hireDate: string;
  /** Why the employee cannot move yet; empty when they can. */
  blockers: string[];
  latestDate: string;
  targets: MoveTarget[];
}

export interface CompanyMoveResult {
  previousEmployeeId: string;
  employeeId: string;
  employeeCode: string;
  companyId: string;
  companyName: string;
  moveDate: string;
}

export interface EmployeeRecord {
  employeeId: string;
  employeeCode: string;
  companyId: string;
  companyName: string;
  hireDate: string;
  leftOn: string | null;
  status: number;
  isThis: boolean;
}

export interface MoveEmployeeInput {
  targetCompanyId: string;
  moveDate: string;
  departmentId: string;
  designationId: string;
  branchId: string;
  managerId: string | null;
  salaryStructureId: number | null;
  baseSalary: number | null;
  reason: string;
}
