import { z } from 'zod';
import { PerformanceMessages } from '@/features/performance/messages';

const date = (message: string) => z.string().regex(/^\d{4}-\d{2}-\d{2}$/, message);

export const cycleSchema = z.object({
  name: z.string().trim().min(1, PerformanceMessages.EnterName).max(100),
  periodStart: date(PerformanceMessages.EnterFirstDay),
  periodEnd: date(PerformanceMessages.EnterLastDay),
  dueDate: date(PerformanceMessages.EnterWhenReviewsAreDue),
})
  .refine((v) => v.periodEnd >= v.periodStart, { path: ['periodEnd'], message: PerformanceMessages.PeriodCannotEndBeforeIt })
  .refine((v) => v.dueDate >= v.periodStart, { path: ['dueDate'], message: PerformanceMessages.ReviewsCannotBeDueBefore });
export type CycleForm = z.infer<typeof cycleSchema>;

/** Self and manager reviews need words; HR's sign-off note is optional. */
export const ratingSchema = (commentRequired: boolean) => z.object({
  rating: z.number({ error: PerformanceMessages.ChooseRating }).int().min(1, PerformanceMessages.ChooseRating).max(5),
  comments: z.string().trim().max(4000).optional(),
}).refine((v) => !commentRequired || !!v.comments?.trim(), { path: ['comments'], message: PerformanceMessages.WriteFewWordsWithRating });
export type RatingForm = { rating: number; comments?: string };

export const goalSchema = z.object({
  title: z.string().trim().min(1, PerformanceMessages.EnterTitle).max(200),
  description: z.string().trim().max(2000).optional().or(z.literal('')),
  targetDate: date(PerformanceMessages.EnterTargetDate),
  employeeId: z.number().int().positive().optional(),
});
export type GoalForm = z.infer<typeof goalSchema>;

export const progressSchema = z.object({
  progress: z.number({ error: PerformanceMessages.EnterNumber }).int(PerformanceMessages.WholeNumbersOnly).min(0, PerformanceMessages.From0).max(100, PerformanceMessages.UpTo100),
  note: z.string().trim().max(500).optional().or(z.literal('')),
});
export type ProgressForm = z.infer<typeof progressSchema>;
