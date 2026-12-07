export interface MoveChoice {
  id: number;
  name: string;
}

export interface MoveTarget {
  companyId: number;
  name: string;
  code: string;
  lastPaidMonth: string | null;
  earliestDate: string;
  departments: MoveChoice[];
  designations: { id: number; title: string; departmentId: number }[];
  branches: MoveChoice[];
  managers: MoveChoice[];
  structures: MoveChoice[];
}

export interface CompanyMoveOptions {
  employeeId: number;
  employeeName: string;
  companyName: string;
  hireDate: string;
  /** Why the employee cannot move yet; empty when they can. */
  blockers: string[];
  latestDate: string;
  targets: MoveTarget[];
}

export interface CompanyMoveResult {
  previousEmployeeId: number;
  employeeId: number;
  employeeCode: string;
  companyId: number;
  companyName: string;
  moveDate: string;
}

export interface EmployeeRecord {
  employeeId: number;
  employeeCode: string;
  companyId: number;
  companyName: string;
  hireDate: string;
  leftOn: string | null;
  status: number;
  isThis: boolean;
}

export interface MoveEmployeeInput {
  targetCompanyId: number;
  moveDate: string;
  departmentId: number;
  designationId: number;
  branchId: number;
  managerId: number | null;
  salaryStructureId: number | null;
  baseSalary: number | null;
  reason: string;
}
