import type { PayrollStatusCode } from '@/features/payroll/types';

export interface StatutoryRow {
  payslipId: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  pan: string | null;
  uan: string | null;
  esicNumber: string | null;
  paidDays: number;
  daysInMonth: number;
  lastWorkingDay: string | null;
  grossWages: number;
  epfWages: number;
  epsWages: number;
  pfEmployee: number;
  pfEmployerEps: number;
  pfEmployerDifference: number;
  esiEmployee: number;
  esiEmployer: number;
  professionalTax: number;
  tds: number;
  /** ESI wages, when ESI was deducted. */
  esiWages: number;
}

export interface StatutoryReport {
  month: number;
  year: number;
  payrollRunId: number | null;
  payrollStatus: PayrollStatusCode | null;
  isFinal: boolean;
  employeeCount: number;
  pfMembers: number;
  esiMembers: number;
  pfEmployee: number;
  pfEmployerEps: number;
  pfEmployerDifference: number;
  esiEmployee: number;
  esiEmployer: number;
  professionalTax: number;
  tds: number;
  totalRemittance: number;
  missingUan: number;
  missingEsicNumber: number;
  missingPan: number;
  rows: StatutoryRow[];
}

export interface StatutoryFile {
  fileName: string;
  contentType: string;
  fileContentBase64: string;
}

export type ReturnKind = 'ecr' | 'esic' | 'pt';

export const TaxRegime = { 1: 'Old regime', 2: 'New regime' } as const;
export type TaxRegimeCode = 1 | 2;

export const DeclarationStatus = { 1: 'Submitted', 2: 'Verified', 3: 'Sent back' } as const;
export type DeclarationStatusCode = 1 | 2 | 3;

export interface TaxDeclaration {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  financialYearStart: number;
  regime: TaxRegimeCode;
  section80C: number;
  section80D: number;
  rentPaidAnnual: number;
  homeLoanInterest: number;
  otherDeductions: number;
  totalDeclared: number;
  status: DeclarationStatusCode;
  reviewerComments: string | null;
  submittedAt: string;
  reviewedAt: string | null;
}

export interface MyTaxDeclaration {
  financialYearStart: number;
  canEdit: boolean;
  declaration: TaxDeclaration | null;
}

export interface DeclarationInput {
  financialYearStart: number;
  regime: TaxRegimeCode;
  section80C: number;
  section80D: number;
  rentPaidAnnual: number;
  homeLoanInterest: number;
  otherDeductions: number;
}

export interface DeclarationQuery {
  pageNumber: number;
  pageSize: number;
  financialYear: number;
  status?: DeclarationStatusCode;
  searchTerm?: string;
}

export interface TdsMonth {
  month: number;
  year: number;
  hasPayslip: boolean;
  gross: number;
  tds: number;
}

export interface TdsStatement {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  pan: string | null;
  companyName: string;
  financialYearStart: number;
  months: TdsMonth[];
  totalGross: number;
  totalTds: number;
  declaration: TaxDeclaration | null;
}

export interface StatutoryIdsInput {
  pan: string | null;
  uan: string | null;
  esicNumber: string | null;
}

export interface GratuityRow {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  departmentName: string | null;
  hireDate: string;
  serviceYears: number;
  serviceMonths: number;
  /** Years the amount counts: a part year over six months counts as one. */
  countedYears: number;
  monthlyBasic: number | null;
  amount: number;
  /** Five years completed. */
  payable: boolean;
}

export interface GratuityReport {
  asOf: string;
  rows: GratuityRow[];
  totalProvision: number;
  payableCount: number;
  withoutSalary: number;
}

export interface BonusRow {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  months: number;
  bonusWages: number;
  bonus: number;
}

export interface BonusReport {
  financialYearStart: number;
  rate: number;
  rows: BonusRow[];
  totalBonusWages: number;
  totalBonus: number;
  notEligible: number;
  payrollMonths: number;
}
