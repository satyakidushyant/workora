import { z } from 'zod';

export const createOrganizationSchema = z.object({
  name: z.string().trim().min(2, 'Enter the organization name').max(200),
  code: z.string().trim().min(2, 'At least 2 characters').max(20).regex(/^[A-Za-z0-9_-]+$/, 'Letters, digits, - and _ only'),
  email: z.union([z.literal(''), z.email('Enter a valid email')]).optional(),
  phone: z.string().trim().max(20).optional(),
  currency: z.string().length(3),
  fiscalYearStartMonth: z.number().int().min(1).max(12),
  planId: z.number().int().positive('Choose a plan'),
  ownerEmail: z.email('Enter the owner email'),
  ownerFirstName: z.string().trim().min(1, 'Required').max(100),
  ownerLastName: z.string().trim().min(1, 'Required').max(100),
});
export type CreateOrganizationForm = z.infer<typeof createOrganizationSchema>;

export const supportReasonSchema = z.object({
  reason: z.string().trim().min(10, 'Describe why you need access (at least 10 characters)').max(500),
});

export const statusReasonSchema = z.object({ reason: z.string().trim().max(500).optional() });
export type StatusReasonForm = z.infer<typeof statusReasonSchema>;

export const subscriptionSchema = z.object({
  planId: z.number().int().positive('Choose a plan'),
  status: z.enum(['Active', 'Trial']),
  endDate: z.string().optional(),
  seatLimit: z.string().regex(/^\d*$/, 'Whole number').optional(),
  companyLimit: z.string().regex(/^\d*$/, 'Whole number').optional(),
});
export type SubscriptionForm = z.infer<typeof subscriptionSchema>;
