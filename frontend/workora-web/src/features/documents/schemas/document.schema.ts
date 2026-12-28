import { z } from 'zod';
import { optionalUuidRef } from '@workora/shared/validations/ids';
import { DocumentMessages } from '@/features/documents/messages';

/** Details of a document. Dates are yyyy-mm-dd or empty. */
export const documentSchema = z.object({
  /** 'employee' or 'company'; only HR picks it when uploading. */
  owner: z.enum(['employee', 'company']),
  employeeId: optionalUuidRef,
  title: z.string().trim().min(1, DocumentMessages.EnterTitle).max(200),
  category: z.number({ error: DocumentMessages.ChooseCategory }).int().min(1, DocumentMessages.ChooseCategory).max(13, DocumentMessages.ChooseCategory),
  issueDate: z.string(),
  expiryDate: z.string(),
  isShared: z.boolean(),
}).superRefine((v, ctx) => {
  if (v.owner === 'employee' && v.employeeId == null) ctx.addIssue({ code: 'custom', path: ['employeeId'], message: DocumentMessages.ChooseEmployee });
  if (v.issueDate && v.expiryDate && v.expiryDate < v.issueDate) {
    ctx.addIssue({ code: 'custom', path: ['expiryDate'], message: DocumentMessages.ExpiryBeforeIssue });
  }
});
export type DocumentForm = z.infer<typeof documentSchema>;

export const rejectSchema = z.object({
  reason: z.string().trim().min(1, DocumentMessages.GiveReason).max(500),
});
export type RejectForm = z.infer<typeof rejectSchema>;
