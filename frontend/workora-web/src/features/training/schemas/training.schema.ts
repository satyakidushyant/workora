import { z } from 'zod';
import { TrainingMessages } from '@/features/training/messages';
import { spanDays } from '../format';

/** Empty or a whole number in [min, max]. */
const optionalWhole = (min: number, max: number) => (v: string) => v === '' || (/^\d+$/.test(v) && Number(v) >= min && Number(v) <= max);

export const programSchema = z.object({
  title: z.string().trim().min(1, TrainingMessages.EnterTitle).max(200),
  description: z.string().trim().max(2000),
  category: z.number({ error: TrainingMessages.ChooseCategory }).int().min(1, TrainingMessages.ChooseCategory).max(7, TrainingMessages.ChooseCategory),
  mode: z.number({ error: TrainingMessages.ChooseMode }).int().min(1, TrainingMessages.ChooseMode).max(3, TrainingMessages.ChooseMode),
  trainerName: z.string().trim().min(1, TrainingMessages.EnterTrainer).max(150),
  location: z.string().trim().max(300),
  startDate: z.string().min(1, TrainingMessages.ChooseStartDate),
  endDate: z.string().min(1, TrainingMessages.ChooseEndDate),
  /** Empty: no seat limit. */
  capacity: z.string().trim().refine(optionalWhole(1, 1000), TrainingMessages.CapacityRange),
  allowSelfEnrol: z.boolean(),
}).superRefine((v, ctx) => {
  if (!v.startDate || !v.endDate) return;
  if (v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: TrainingMessages.EndBeforeStart });
  else if (spanDays(v.startDate, v.endDate) > 366) ctx.addIssue({ code: 'custom', path: ['endDate'], message: TrainingMessages.TooLong });
});
export type ProgramForm = z.infer<typeof programSchema>;

export const nominateSchema = z.object({
  employeeIds: z.array(z.number().int().positive()).max(500),
  /** Empty: no department; otherwise the department's uuid. */
  departmentId: z.union([z.literal(''), z.guid()]),
}).refine((v) => v.employeeIds.length > 0 || v.departmentId !== '', { path: ['employeeIds'], message: TrainingMessages.ChooseWho });
export type NominateForm = z.infer<typeof nominateSchema>;

export const outcomeSchema = z.object({
  completed: z.boolean(),
  /** Empty: no score. */
  score: z.string().trim().refine(optionalWhole(0, 100), TrainingMessages.ScoreRange),
});
export type OutcomeForm = z.infer<typeof outcomeSchema>;

export const feedbackSchema = z.object({
  rating: z.number({ error: TrainingMessages.ChooseRating }).int().min(1, TrainingMessages.ChooseRating).max(5, TrainingMessages.ChooseRating),
  comment: z.string().trim().max(1000),
});
export type FeedbackForm = z.infer<typeof feedbackSchema>;

export const reasonSchema = z.object({
  reason: z.string().trim().min(1, TrainingMessages.GiveReason).max(500),
});
export type ReasonForm = z.infer<typeof reasonSchema>;
