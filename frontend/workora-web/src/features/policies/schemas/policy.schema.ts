import { z } from 'zod';
import { PolicyMessages } from '@/features/policies/messages';

/** A policy's details; the text only when creating. */
export const policySchema = z.object({
  title: z.string().trim().min(1, PolicyMessages.EnterTitle).max(200),
  category: z.number({ error: PolicyMessages.ChooseCategory }).int().min(1, PolicyMessages.ChooseCategory).max(8, PolicyMessages.ChooseCategory),
  summary: z.string().trim().max(1000),
  requiresAcknowledgment: z.boolean(),
  content: z.string().max(100_000),
});
export type PolicyForm = z.infer<typeof policySchema>;

/** The draft version. The effective date is yyyy-mm-dd or empty (today). */
export const draftSchema = z.object({
  content: z.string().max(100_000),
  changeNote: z.string().trim().max(1000),
  effectiveDate: z.string(),
});
export type DraftForm = z.infer<typeof draftSchema>;
