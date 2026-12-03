import { z } from 'zod';
import { PlatformMessages } from '@/features/platform/messages';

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
  reason: z.string().trim().min(10, PlatformMessages.DescribeWhyYouNeedAccess).max(500),
});

export const statusReasonSchema = z.object({ reason: z.string().trim().max(500).optional() });
export type StatusReasonForm = z.infer<typeof statusReasonSchema>;

export const subscriptionSchema = z.object({
  planId: z.number().int().positive(PlatformMessages.ChoosePlan),
  status: z.enum(['Active', 'Trial']),
  endDate: z.string().optional(),
  seatLimit: z.string().regex(/^\d*$/, PlatformMessages.WholeNumber).optional(),
  companyLimit: z.string().regex(/^\d*$/, PlatformMessages.WholeNumber).optional(),
});
export type SubscriptionForm = z.infer<typeof subscriptionSchema>;
