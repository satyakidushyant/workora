import type { PayrollStatusCode } from '@/features/payroll/types';

export interface StatutoryRow {
  payslipId: string;
  employeeId: string;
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
  payrollRunId: string | null;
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

export const TaxProofSection = { 1: 'Section 80C', 2: 'Section 80D', 3: 'Rent', 4: 'Home loan interest', 5: 'Other deductions' } as const;
export type TaxProofSectionCode = 1 | 2 | 3 | 4 | 5;
export const TaxProofStatus = { 1: 'To check', 2: 'Verified', 3: 'Rejected' } as const;
export type TaxProofStatusCode = 1 | 2 | 3;

/** A receipt or certificate uploaded for a section of a declaration, and Finance's check of it (FR-29.5). */
export interface TaxProof {
  id: string;
  section: TaxProofSectionCode;
  amount: number;
  description: string | null;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAt: string;
  status: TaxProofStatusCode;
  reviewerComments: string | null;
  reviewedAt: string | null;
}

/** A section's declared, verified and still-to-check amounts, and what tax is worked out with. */
export interface TaxProofSectionSummary {
  section: TaxProofSectionCode;
  declared: number;
  verified: number;
  pending: number;
  allowed: number;
}

export interface TaxProofInput {
  financialYearStart: number;
  section: TaxProofSectionCode;
  amount: number;
  description?: string;
  file: File;
}

/** Cities where half the basic counts for the HRA exemption; anywhere else it is 40%. The last four from 2026-27. */
export const RentCity = { 1: 'Delhi', 2: 'Mumbai', 3: 'Kolkata', 4: 'Chennai', 5: 'Bengaluru', 6: 'Hyderabad', 7: 'Pune', 8: 'Ahmedabad' } as const;
export type RentCityCode = keyof typeof RentCity;
export const ELSEWHERE = 'Another city or town';

export interface TaxDeclaration {
  id: string;
  employeeId: string;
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
  proofs: TaxProof[];
  sections: TaxProofSectionSummary[];
  proofsPending: number;
  /** When Finance closed proof checking; from then on tax follows the verified proofs. */
  proofsClosedAt: string | null;
  /** Null for anywhere else. */
  rentCity: RentCityCode | null;
  /** Taxable salary and tax from an earlier employer in the year. */
  previousEmployerIncome: number;
  previousEmployerTax: number;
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
  rentCity: RentCityCode | null;
  previousEmployerIncome: number;
  previousEmployerTax: number;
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
  employeeId: string;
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
  employeeId: string;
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
  employeeId: string;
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
