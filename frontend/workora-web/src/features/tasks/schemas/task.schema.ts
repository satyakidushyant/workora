import { z } from 'zod';
import { TaskMessages } from '@/features/tasks/messages';

export const taskSchema = z.object({
  title: z.string().trim().min(1, TaskMessages.EnterTitle).max(200),
  description: z.string().trim().max(2000).optional().or(z.literal('')),
  priority: z.number().int().min(1).max(4),
  dueDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, TaskMessages.EnterDueDate),
  assigneeId: z.number().int().positive().optional(),
});
export type TaskForm = z.infer<typeof taskSchema>;

export const commentSchema = z.object({
  body: z.string().trim().min(1, TaskMessages.WriteSomething).max(2000),
});
export type CommentForm = z.infer<typeof commentSchema>;

export const sendBackSchema = z.object({
  comment: z.string().trim().min(1, TaskMessages.SayWhatStillNeedsDoing).max(2000),
});
export type SendBackForm = z.infer<typeof sendBackSchema>;
