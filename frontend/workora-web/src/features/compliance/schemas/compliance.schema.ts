import { z } from 'zod';
import { ComplianceMessages } from '@/features/compliance/messages';

const clean = (v: string | undefined) => (v ?? '').replace(/\s+/g, '').toUpperCase();
const optionalId = (pattern: RegExp, message: string) =>
  z.string().optional().refine((v) => !clean(v) || pattern.test(clean(v)), message);

export const statutoryIdsSchema = z.object({
  pan: optionalId(/^[A-Z]{5}[0-9]{4}[A-Z]$/, 'PAN is 10 characters, like ABCDE1234F'),
  uan: optionalId(/^[0-9]{12}$/, 'UAN is 12 digits'),
  esicNumber: optionalId(/^([0-9]{10}|[0-9]{17})$/, 'ESIC number is 10 digits (or 17)'),
});
export type StatutoryIdsForm = z.infer<typeof statutoryIdsSchema>;

/** Blank becomes null; spaces are removed and letters upper-cased, like the server does. */
export function toStatutoryIds(v: StatutoryIdsForm) {
  const n = (s: string | undefined) => clean(s) || null;
  return { pan: n(v.pan), uan: n(v.uan), esicNumber: n(v.esicNumber) };
}

const amount = (max: number, label: string) =>
  z.number({ error: ComplianceMessages.EnterAmount0IfNone }).min(0, ComplianceMessages.CannotBeNegative).max(max, ComplianceMessages.IsAtMost(label, max.toLocaleString('en-IN')));

export const declarationSchema = z.object({
  regime: z.union([z.literal(1), z.literal(2)]),
  section80C: amount(150000, ComplianceMessages.Section80C),
  section80D: amount(100000, ComplianceMessages.Section80D),
  rentPaidAnnual: amount(10000000, 'Rent'),
  homeLoanInterest: amount(200000, ComplianceMessages.HomeLoanInterest),
  otherDeductions: amount(10000000, ComplianceMessages.OtherDeductions),
  /** 0 is anywhere outside the listed cities. */
  rentCity: z.number().int().min(0).max(8),
  previousEmployerIncome: amount(1000000000, 'Salary'),
  previousEmployerTax: amount(1000000000, 'Tax'),
}).refine((v) => v.previousEmployerTax <= v.previousEmployerIncome, { path: ['previousEmployerTax'], message: ComplianceMessages.EarlierTaxAboveIncome });
export type DeclarationForm = z.infer<typeof declarationSchema>;

export const rejectSchema = z.object({
  comments: z.string().trim().min(1, ComplianceMessages.SayWhatEmployeeNeedsTo).max(500),
});
export type RejectForm = z.infer<typeof rejectSchema>;
