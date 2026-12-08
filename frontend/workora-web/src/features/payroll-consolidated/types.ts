/** Figures of approved and paid payroll: cost is gross plus the employer's PF and ESI. */
export interface ConsolidatedFigures {
  payslips: number;
  gross: number;
  deductions: number;
  net: number;
  employerPf: number;
  employerEsi: number;
  cost: number;
}

/** A company's payroll in a month. */
export interface ConsolidatedCell {
  companyId: number;
  figures: ConsolidatedFigures;
  hasOffCycle: boolean;
  /** Runs not approved yet; they are not in the figures. */
  pendingRuns: number;
}

export interface ConsolidatedMonth {
  /** yyyy-MM */
  month: string;
  companies: ConsolidatedCell[];
  total: ConsolidatedFigures;
  pendingRuns: number;
}

export interface ConsolidatedCompany {
  id: number;
  name: string;
  total: ConsolidatedFigures;
  pendingRuns: number;
}

/** Payroll of every company the caller may see, month by month (FR-28.8). */
export interface ConsolidatedPayroll {
  from: string;
  to: string;
  companies: ConsolidatedCompany[];
  months: ConsolidatedMonth[];
  total: ConsolidatedFigures;
  pendingRuns: number;
}

/** Months as yyyy-MM; leave both out for the current financial year. */
export interface ConsolidatedPayrollQuery {
  from?: string;
  to?: string;
}
