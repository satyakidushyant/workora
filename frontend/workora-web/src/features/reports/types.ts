/** The standard reports, as the API names them in export URLs. */
export type ReportKind = 'headcount' | 'attrition' | 'leave' | 'attendance' | 'payroll';

export interface ReportOptions {
  teamOnly: boolean;
  canSeePayroll: boolean;
  canExport: boolean;
  canSeeAllCompanies: boolean;
  scopeLabel: string;
}

export interface ReportScope { label: string; teamOnly: boolean; allCompanies: boolean }
export interface CountItem { label: string; count: number }

export interface HeadcountMonth { year: number; month: number; headcount: number; joiners: number; leavers: number }
export interface HeadcountReport {
  scope: ReportScope;
  asOf: string;
  total: number;
  joinedThisMonth: number;
  leftThisMonth: number;
  byStatus: CountItem[];
  byDepartment: CountItem[];
  byBranch: CountItem[];
  byGender: CountItem[];
  byEmploymentType: CountItem[];
  byCompany: CountItem[];
  trend: HeadcountMonth[];
}

export interface AttritionMonth { month: number; opening: number; joiners: number; leavers: number; closing: number; rate: number }
export interface AttritionGroup { label: string; opening: number; closing: number; leavers: number; rate: number }
export interface Leaver {
  employeeId: number;
  name: string;
  employeeCode: string;
  department: string;
  hireDate: string;
  exitDate: string;
  voluntary: boolean;
  reason: string | null;
  tenureMonths: number;
}
export interface AttritionReport {
  scope: ReportScope;
  year: number;
  opening: number;
  joiners: number;
  leavers: number;
  voluntary: number;
  involuntary: number;
  closing: number;
  averageHeadcount: number;
  rate: number;
  months: AttritionMonth[];
  byDepartment: AttritionGroup[];
  byCompany: AttritionGroup[];
  leaverList: Leaver[];
}

export interface LeaveTypeUsage { leaveType: string; allocated: number; taken: number; pending: number; employees: number; rate: number | null }
export interface LeaveGroup { label: string; taken: number; pending: number; employees: number }
export interface LeaveReport {
  scope: ReportScope;
  year: number;
  allocated: number;
  taken: number;
  pending: number;
  employees: number;
  rate: number | null;
  byType: LeaveTypeUsage[];
  byDepartment: LeaveGroup[];
  byCompany: LeaveGroup[];
  byMonth: { month: number; taken: number }[];
}

export interface AttendanceGroup {
  label: string;
  present: number;
  late: number;
  halfDay: number;
  absent: number;
  onLeave: number;
  rate: number | null;
  lateRate: number | null;
}
export interface AttendanceReport {
  scope: ReportScope;
  year: number;
  month: number;
  total: AttendanceGroup;
  byDepartment: AttendanceGroup[];
  byCompany: AttendanceGroup[];
}

export interface PayrollPeriod { year: number; month: number; employees: number; gross: number; deductions: number; net: number; averageGross: number; change: number | null }
export interface PayrollGroup { label: string; employees: number; gross: number; net: number; share: number }
export interface PayrollReport {
  scope: ReportScope;
  months: number;
  gross: number;
  deductions: number;
  net: number;
  periods: PayrollPeriod[];
  latestYear: number | null;
  latestMonth: number | null;
  byDepartment: PayrollGroup[];
  byCompany: PayrollGroup[];
}

/** The choices a report is read with; only the ones a report uses are sent. */
export interface ReportQuery {
  year?: number;
  month?: number;
  months?: number;
  allCompanies?: boolean;
}

/** The kind of values a report builder column holds. */
export type BuilderColumnType = 'text' | 'number' | 'date';

/** is / is not / contains (text); greater or less than (numbers, dates). */
export type BuilderFilterOp = 'is' | 'isNot' | 'contains' | 'gt' | 'lt';

export interface BuilderColumn {
  key: string;
  label: string;
  type: BuilderColumnType;
  /** Chosen when a new report starts. */
  isDefault?: boolean;
}

export interface BuilderDataset {
  key: string;
  label: string;
  description: string;
  /** Read for a period (from–to). */
  hasDates: boolean;
  columns: BuilderColumn[];
}

export interface BuilderFilter {
  column: string;
  op: BuilderFilterOp;
  value: string;
}

/** A report of the builder; the server checks it and works it out. */
export interface ReportDefinition {
  dataset: string;
  columns: string[];
  filters: BuilderFilter[];
  from: string | null;
  to: string | null;
  groupBy: string | null;
  sortBy: string | null;
  sortDescending: boolean;
}

export interface SavedReport {
  id: number;
  name: string;
  isShared: boolean;
  /** Saved by the caller, who alone may change or delete it. */
  isMine: boolean;
  ownerName: string;
  savedAt: string;
  definition: ReportDefinition;
}

export interface ReportBuilderOptions {
  datasets: BuilderDataset[];
  saved: SavedReport[];
  canExport: boolean;
  canCombine: boolean;
  teamOnly: boolean;
  scopeLabel: string;
  previewRows: number;
  maxRows: number;
  maxDays: number;
}

export interface ReportBuilderResult {
  columns: BuilderColumn[];
  /** Up to previewRows rows; values follow the columns (dates as yyyy-MM-dd). */
  rows: (string | number | null)[][];
  totalRows: number;
  scopeLabel: string;
}
