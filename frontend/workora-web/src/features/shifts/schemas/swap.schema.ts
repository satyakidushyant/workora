import { z } from 'zod';
import { uuidRef } from '@workora/shared/validations/ids';
import { SwapMessages } from '@/features/shifts/messages';

export const SWAP_TEXT_MAX = 500;

export const swapSchema = z.object({
  swapDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, SwapMessages.ChooseDate),
  colleagueId: uuidRef(SwapMessages.ChooseAColleague),
  reason: z.string().trim().min(1, SwapMessages.EnterReason).max(SWAP_TEXT_MAX, SwapMessages.TooLong(SWAP_TEXT_MAX)),
});
export type SwapForm = z.infer<typeof swapSchema>;

export const swapNoteSchema = z.object({ note: z.string().trim().max(SWAP_TEXT_MAX, SwapMessages.TooLong(SWAP_TEXT_MAX)).optional() });
export type SwapNoteForm = z.infer<typeof swapNoteSchema>;
