import { z } from 'zod';
import { OrganizationLimits, OrganizationProfileMessages, PlatformMessages } from '@/features/platform/messages';

export const createOrganizationSchema = z.object({
  name: z.string().trim().min(2, PlatformMessages.EnterOrganizationName).max(200),
  code: z.string().trim().min(2, PlatformMessages.AtLeast2Characters).max(20).regex(/^[A-Za-z0-9_-]+$/, PlatformMessages.LettersDigitsAndOnly),
  email: z.union([z.literal(''), z.email(PlatformMessages.EnterValidEmail)]).optional(),
  phone: z.string().trim().max(20).optional(),
  currency: z.string().length(3),
  fiscalYearStartMonth: z.number().int().min(1).max(12),
  planId: z.number().int().positive(PlatformMessages.ChoosePlan),
  ownerEmail: z.email(PlatformMessages.EnterOwnerEmail),
  ownerFirstName: z.string().trim().min(1, PlatformMessages.Required).max(100),
  ownerLastName: z.string().trim().min(1, PlatformMessages.Required).max(100),
});
export type CreateOrganizationForm = z.infer<typeof createOrganizationSchema>;

export const supportReasonSchema = z.object({
  reason: z.string().trim().min(10, PlatformMessages.DescribeWhyYouNeedAccess).max(500).refine((r) => !/[\u0000-\u001f\u007f]/.test(r), PlatformMessages.DescribeWhyYouNeedAccess),
  allowChanges: z.boolean(),
});

export type SupportReasonForm = z.infer<typeof supportReasonSchema>;

/** Suspending or cancelling needs a reason (FR-02.4); reactivating does not. */
export const statusReasonSchema = z.object({
  reason: z.string().trim().min(OrganizationLimits.ReasonMin, OrganizationProfileMessages.ReasonRequired).max(OrganizationLimits.ReasonMax, OrganizationProfileMessages.ReasonMax),
});
export const noReasonSchema = z.object({ reason: z.string().optional() });

/** An organization's profile as a SuperAdmin edits it (FR-02.4). */
export const organizationProfileSchema = z.object({
  name: z.string().trim().min(1, OrganizationProfileMessages.Required).max(OrganizationLimits.NameMax, OrganizationProfileMessages.NameMax),
  legalName: z.string().trim().max(OrganizationLimits.LegalNameMax, OrganizationProfileMessages.LegalNameMax),
  primaryEmail: z.string().trim().max(OrganizationLimits.EmailMax, OrganizationProfileMessages.EmailInvalid).pipe(z.email(OrganizationProfileMessages.EmailInvalid)),
  phone: z.string().trim().max(OrganizationLimits.PhoneMax, OrganizationProfileMessages.PhoneMax),
  countryCode: z.string().trim().regex(/^[A-Za-z]{2}$/, OrganizationProfileMessages.CountryInvalid),
  timeZone: z.string().min(1, OrganizationProfileMessages.TimeZoneRequired),
});
export type OrganizationProfileForm = z.infer<typeof organizationProfileSchema>;
export type StatusReasonForm = z.infer<typeof noReasonSchema>;

export const subscriptionSchema = z.object({
  planId: z.number().int().positive(PlatformMessages.ChoosePlan),
  status: z.enum(['Active', 'Trial']),
  endDate: z.string().optional(),
  seatLimit: z.string().regex(/^\d*$/, PlatformMessages.WholeNumber).optional(),
  companyLimit: z.string().regex(/^\d*$/, PlatformMessages.WholeNumber).optional(),
});
export type SubscriptionForm = z.infer<typeof subscriptionSchema>;
