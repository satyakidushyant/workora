/** Payroll run statuses (backend PayrollStatus). */
export const PayrollStatus = { 1: 'Draft', 2: 'Calculated', 3: 'Approved', 4: 'Paid', 5: 'Cancelled' } as const;
export type PayrollStatusCode = keyof typeof PayrollStatus;

/** Salary component kinds (backend ComponentType). */
export const ComponentType = { 1: 'Earning', 2: 'Deduction' } as const;
export type ComponentTypeCode = keyof typeof ComponentType;

/** How a component is worked out (backend CalculationType). */
export const CalculationType = { 1: 'Fixed amount', 2: '% of basic', 3: '% of gross', 4: 'Formula' } as const;
export type CalculationTypeCode = keyof typeof CalculationType;

/** Payslip payment status (backend PaymentStatus). */
export const PaymentStatus = { 1: 'Pending', 2: 'Paid', 3: 'Failed' } as const;
export type PaymentStatusCode = keyof typeof PaymentStatus;

export interface PayrollRun {
  id: string;
  companyId: string;
  /** Null for a run of the whole company (FR-28.1). */
  branchId?: string | null;
  branchName?: string | null;
  periodMonth: number;
  periodYear: number;
  status: PayrollStatusCode;
  totalGrossPay: number;
  totalDeductions: number;
  totalNetPay: number;
  totalEmployees: number;
  processedAt: string | null;
  approvedBy: string | null;
  approvedAt: string | null;
  disbursedAt: string | null;
  createdAt: string;
  /** 1: the month's payroll; 2: an off-cycle adjustment run correcting a locked month. */
  runType: PayrollRunTypeCode;
  /** Why an off-cycle run was made. */
  reason: string | null;
  /** Only set right after a calculation. */
  employeesWithoutSalary?: number | null;
}

export interface PayslipItem {
  id: string;
  componentName: string;
  componentCode: string;
  type: ComponentTypeCode;
  amount: number;
}

export interface Payslip {
  id: string;
  payrollRunId: string;
  periodMonth: number;
  periodYear: number;
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  grossSalary: number;
  totalDeductions: number;
  netSalary: number;
  paymentStatus: PaymentStatusCode;
  paymentDate: string | null;
  items: PayslipItem[];
  createdAt: string;
  /** Days paid (days employed less loss of pay); null on payslips calculated before it was kept. */
  paidDays?: number | null;
  /** Loss-of-pay days: unpaid leave and days marked absent (a half day counts 0.5). */
  lopDays?: number | null;
  /** From an off-cycle adjustment run. */
  isOffCycle?: boolean;
}

/** Someone taxed at 20% in a run because no PAN was on file when it was calculated. */
export interface NoPanTax {
  employeeId: string;
  employeeCode: string;
  employeeName: string;
  tax: number;
  /** A PAN has been added since; calculating again uses the normal tax. */
  panAdded: boolean;
}

export interface PayrollRunDetail extends Omit<PayrollRun, 'totalEmployees'> {
  payslips: Payslip[];
  /** Filled only while the run waits for approval. */
  taxedWithoutPan: NoPanTax[];
}

export interface SalaryComponent {
  id: string;
  salaryStructureId: string;
  name: string;
  code: string;
  type: ComponentTypeCode;
  calculationType: CalculationTypeCode;
  defaultValue: number;
  isTaxable: boolean;
  /** The formula, when worked out by one (calculationType 4). */
  formula: string | null;
  /** Counts towards PF (EPF) wages; earnings only. */
  isPfWage: boolean;
  /** Counts towards ESI wages; earnings only. */
  isEsiWage: boolean;
}

export interface SalaryStructure {
  id: string;
  /** Row version; sent back on save so a save over someone else's change is refused. */
  version: number;
  companyId: string;
  name: string;
  description: string | null;
  components: SalaryComponent[];
  isActive: boolean;
  createdAt: string;
}

export interface SalaryComponentInput {
  name: string;
  code: string;
  type: ComponentTypeCode;
  calculationType: CalculationTypeCode;
  defaultValue: number;
  isTaxable: boolean;
  formula?: string | null;
  isPfWage?: boolean;
  isEsiWage?: boolean;
}

/** A structure worked out for one monthly basic over a full month (POST /payroll/structures/preview). */
export interface SalaryPreview {
  lines: { name: string; code: string; type: ComponentTypeCode; amount: number }[];
  gross: number;
  deductions: number;
  net: number;
  /** The basic and the earnings that count towards PF. */
  pfWages: number;
  /** The earnings that count towards ESI. */
  esiWages: number;
}

export interface SalaryStructureInput {
  /** The version that was loaded; a newer one on the server refuses the save. */
  version?: number;
  name: string;
  description: string | null;
  components: SalaryComponentInput[];
}

export interface SalaryAssignment {
  id: string;
  employeeId: string;
  salaryStructureId: string;
  salaryStructureName: string;
  baseSalary: number;
  effectiveFrom: string;
  effectiveTo: string | null;
  isActive: boolean;
  components: SalaryComponent[];
}

export interface AssignSalaryInput {
  employeeId: string;
  salaryStructureId: string;
  baseSalary: number;
  effectiveFrom: string;
  effectiveTo: string | null;
}

export interface DisbursementRow {
  employeeCode: string;
  employeeName: string;
  amount: number;
  accountHolderName: string | null;
  bankName: string | null;
  accountNumber: string | null;
  branchCode: string | null;
}

export interface DisbursementFile {
  payrollRunId: string;
  periodMonth: number;
  periodYear: number;
  totalAmount: number;
  missingBankDetails: number;
  rows: DisbursementRow[];
}

export interface PayrollRunQuery {
  pageNumber: number;
  pageSize: number;
  status?: PayrollStatusCode;
}

export type PayrollRunTypeCode = 1 | 2;

/** One adjustment of an off-cycle run. */
export interface OffCycleLine {
  employeeId: string;
  name: string;
  type: ComponentTypeCode;
  amount: number;
}

export interface OffCycleInput {
  periodMonth: number;
  periodYear: number;
  reason: string;
  lines: OffCycleLine[];
}

/** A run's link and status, as the month's coverage shows it. */
export interface CoverageRun { runId: string; status: PayrollStatusCode }

/** How a month is paid: by one company-wide run, branch by branch, or not yet (FR-28.1). */
export interface PayrollCoverage {
  year: number;
  month: number;
  mode: 'none' | 'company' | 'branches';
  companyRun: CoverageRun | null;
  branches: { branchId: string; branchName: string; employeeCount: number; run: CoverageRun | null }[];
  employeesWithoutBranch: number;
}
