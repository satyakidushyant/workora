import { z } from 'zod';
import { uuidRef } from '@workora/shared/validations/ids';
import { HelpdeskMessages } from '@/features/helpdesk/messages';

export const ticketSchema = z.object({
  category: z.number({ error: HelpdeskMessages.ChooseCategory }).int().min(1, HelpdeskMessages.ChooseCategory).max(6, HelpdeskMessages.ChooseCategory),
  priority: z.number().int().min(1).max(4),
  subject: z.string().trim().min(1, HelpdeskMessages.EnterSubject).max(200),
  description: z.string().trim().min(1, HelpdeskMessages.DescribeProblem).max(2000),
});
export type TicketForm = z.infer<typeof ticketSchema>;

export const triageSchema = z.object({
  category: z.number().int().min(1).max(6),
  priority: z.number().int().min(1).max(4),
});
export type TriageForm = z.infer<typeof triageSchema>;

export const replySchema = z.object({
  body: z.string().trim().min(1, HelpdeskMessages.WriteSomething).max(2000),
  internal: z.boolean(),
});
export type ReplyForm = z.infer<typeof replySchema>;

export const resolveSchema = z.object({
  comment: z.string().trim().min(1, HelpdeskMessages.SayHowSolved).max(2000),
});
export const reopenSchema = z.object({
  comment: z.string().trim().min(1, HelpdeskMessages.SayWhatIsWrong).max(2000),
});
export type MoveForm = z.infer<typeof resolveSchema>;

export const assignSchema = z.object({
  assigneeId: uuidRef(HelpdeskMessages.ChooseAgent),
});
export type AssignForm = z.infer<typeof assignSchema>;
