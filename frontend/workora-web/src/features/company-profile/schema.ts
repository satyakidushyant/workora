import { z } from 'zod';
import { stateLabel } from '@/features/company-setup/states';
import { CompanyProfileMessages as Msg } from './messages';
import {
  GST_STATE_CODES, gstinMatchesPan, gstinMatchesState, isCin, isEsicCode, isGstin, isPan, isPfCode, isPtNumber, isTan, normalizeCode, normalizeId,
} from './statutory';

const text = (max: number) => z.string().trim().max(max);

export const companyProfileSchema = z.object({
  name: z.string().trim().min(1, Msg.Required).max(200, Msg.NameTooLong),
  email: z.string().trim().max(255).refine((v) => v === '' || z.email().safeParse(v).success, Msg.InvalidEmail),
  phone: text(50),
  website: text(255),
  address: text(500),
  currency: z.string().min(3).max(10),
  fiscalYearStartMonth: z.number().int().min(1).max(12),
  stateCode: z.string(),
  registrationNumber: text(100),
  taxId: text(100),
  tan: text(20).refine((v) => !normalizeId(v) || isTan(normalizeId(v)), Msg.TanFormat),
  gstin: text(20).refine((v) => !normalizeId(v) || isGstin(normalizeId(v)), Msg.GstinFormat),
  pfEstablishmentCode: text(30).refine((v) => !normalizeCode(v) || isPfCode(normalizeCode(v)), Msg.PfFormat),
  esicEmployerCode: text(30).refine((v) => !normalizeId(v) || isEsicCode(normalizeId(v)), Msg.EsicFormat),
  ptRegistrationNumber: text(40).refine((v) => !normalizeCode(v) || isPtNumber(normalizeCode(v)), Msg.PtFormat),
  taxSignatoryName: text(150),
  taxSignatoryDesignation: text(100),
}).superRefine((v, ctx) => {
  if (v.taxSignatoryDesignation && !v.taxSignatoryName) ctx.addIssue({ code: 'custom', path: ['taxSignatoryName'], message: Msg.SignatoryNameRequired });
  if (v.taxSignatoryName && !v.taxSignatoryDesignation) ctx.addIssue({ code: 'custom', path: ['taxSignatoryDesignation'], message: Msg.SignatoryDesignationRequired });
  const gstin = normalizeId(v.gstin);
  const pan = normalizeId(v.taxId);
  const indian = v.currency === 'INR';
  if (indian && normalizeId(v.registrationNumber) && !isCin(normalizeId(v.registrationNumber))) {
    ctx.addIssue({ code: 'custom', path: ['registrationNumber'], message: Msg.CinFormat });
  }
  if (indian && pan && !isPan(pan)) ctx.addIssue({ code: 'custom', path: ['taxId'], message: Msg.PanFormat });
  if (indian && gstin && pan && !gstinMatchesPan(gstin, pan)) ctx.addIssue({ code: 'custom', path: ['gstin'], message: Msg.GstinPan });
  if (gstin && v.stateCode && !gstinMatchesState(gstin, v.stateCode)) {
    ctx.addIssue({ code: 'custom', path: ['gstin'], message: Msg.GstinState(stateLabel(v.stateCode), GST_STATE_CODES[v.stateCode] ?? '') });
  }
});
export type CompanyProfileForm = z.infer<typeof companyProfileSchema>;

/** The request body: empty fields as null and every registration in upper case without spaces. */
export function toProfileRequest(v: CompanyProfileForm) {
  const orNull = (s: string) => (s.trim() === '' ? null : s.trim());
  const id = (s: string) => normalizeId(s) || null;
  const code = (s: string) => normalizeCode(s) || null;
  return {
    name: v.name.trim(), email: orNull(v.email), phone: orNull(v.phone), website: orNull(v.website), address: orNull(v.address),
    currency: v.currency, fiscalYearStartMonth: v.fiscalYearStartMonth, stateCode: v.stateCode || null,
    registrationNumber: id(v.registrationNumber), taxId: id(v.taxId), tan: id(v.tan), gstin: id(v.gstin),
    pfEstablishmentCode: code(v.pfEstablishmentCode), esicEmployerCode: id(v.esicEmployerCode), ptRegistrationNumber: code(v.ptRegistrationNumber),
    taxSignatoryName: orNull(v.taxSignatoryName), taxSignatoryDesignation: orNull(v.taxSignatoryDesignation),
  };
}
