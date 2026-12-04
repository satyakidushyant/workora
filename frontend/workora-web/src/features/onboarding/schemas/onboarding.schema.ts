import { z } from 'zod';
import { OnboardingMessages } from '@/features/onboarding/messages';

const owner = z.number({ error: OnboardingMessages.ChooseOwner }).int().min(1, OnboardingMessages.ChooseOwner).max(5, OnboardingMessages.ChooseOwner);
/** 0 in the select means "no document". */
const documentType = z.number().int().min(0).max(6);

export const checklistItemSchema = z.object({
  title: z.string().trim().min(1, OnboardingMessages.EnterTitle).max(150),
  description: z.string().trim().max(1000),
  owner,
  isMandatory: z.boolean(),
  dueDays: z.number({ error: OnboardingMessages.DueDaysRange }).int(OnboardingMessages.DueDaysRange)
    .min(-30, OnboardingMessages.DueDaysRange).max(90, OnboardingMessages.DueDaysRange),
  documentType,
});
export type ChecklistItemForm = z.infer<typeof checklistItemSchema>;

export const extraItemSchema = z.object({
  title: z.string().trim().min(1, OnboardingMessages.EnterTitle).max(150),
  description: z.string().trim().max(1000),
  owner,
  isMandatory: z.boolean(),
  dueDate: z.string().min(1, OnboardingMessages.ChooseDueDate),
  documentType,
});
export type ExtraItemForm = z.infer<typeof extraItemSchema>;

export const startSchema = z.object({
  employeeId: z.number({ error: OnboardingMessages.ChooseEmployee }).int().positive(OnboardingMessages.ChooseEmployee),
  /** Empty: the employee's hire date. */
  startDate: z.string(),
});
export type StartForm = z.infer<typeof startSchema>;

export const reasonSchema = z.object({
  reason: z.string().trim().min(1, OnboardingMessages.GiveReason).max(500),
});
export type ReasonForm = z.infer<typeof reasonSchema>;

const documentExtensions = ['.pdf', '.jpg', '.jpeg', '.png', '.webp'];
export const maxDocumentBytes = 5 * 1024 * 1024;

/** Checks a chosen document before upload; returns the problem, or null when it is fine. */
export function documentProblem(file: Pick<File, 'name' | 'size'> | null | undefined): string | null {
  if (!file) return OnboardingMessages.ChooseFile;
  const dot = file.name.lastIndexOf('.');
  if (dot < 0 || !documentExtensions.includes(file.name.slice(dot).toLowerCase())) return OnboardingMessages.FileType;
  if (file.size > maxDocumentBytes) return OnboardingMessages.FileTooLarge;
  return null;
}
