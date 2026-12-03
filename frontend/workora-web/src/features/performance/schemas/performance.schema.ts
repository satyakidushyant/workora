import { z } from 'zod';

const date = (message: string) => z.string().regex(/^\d{4}-\d{2}-\d{2}$/, message);

export const cycleSchema = z.object({
  name: z.string().trim().min(1, 'Enter a name').max(100),
  periodStart: date('Enter the first day'),
  periodEnd: date('Enter the last day'),
  dueDate: date('Enter when reviews are due'),
})
  .refine((v) => v.periodEnd >= v.periodStart, { path: ['periodEnd'], message: 'The period cannot end before it starts' })
  .refine((v) => v.dueDate >= v.periodStart, { path: ['dueDate'], message: 'Reviews cannot be due before the period starts' });
export type CycleForm = z.infer<typeof cycleSchema>;

/** Self and manager reviews need words; HR's sign-off note is optional. */
export const ratingSchema = (commentRequired: boolean) => z.object({
  rating: z.number({ error: 'Choose a rating' }).int().min(1, 'Choose a rating').max(5),
  comments: z.string().trim().max(4000).optional(),
}).refine((v) => !commentRequired || !!v.comments?.trim(), { path: ['comments'], message: 'Write a few words with the rating' });
export type RatingForm = { rating: number; comments?: string };

export const goalSchema = z.object({
  title: z.string().trim().min(1, 'Enter a title').max(200),
  description: z.string().trim().max(2000).optional().or(z.literal('')),
  targetDate: date('Enter the target date'),
  employeeId: z.number().int().positive().optional(),
});
export type GoalForm = z.infer<typeof goalSchema>;

export const progressSchema = z.object({
  progress: z.number({ error: 'Enter a number' }).int('Whole numbers only').min(0, 'From 0').max(100, 'Up to 100'),
  note: z.string().trim().max(500).optional().or(z.literal('')),
});
export type ProgressForm = z.infer<typeof progressSchema>;
