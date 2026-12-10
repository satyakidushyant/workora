import { z } from 'zod';
import { OpenAsOrganizationMessages as M } from '../messages';

/** Same rules as the API: 5 to 500 characters, one line (it travels as an HTTP header). */
export const openAsOrganizationSchema = z.object({
  reason: z.string().trim().min(5, M.ReasonRequired).max(500, M.ReasonTooLong).refine((r) => !/[\u0000-\u001f\u007f]/.test(r), M.ReasonOneLine),
  allowChanges: z.boolean(),
});

export type OpenAsOrganizationForm = z.infer<typeof openAsOrganizationSchema>;
