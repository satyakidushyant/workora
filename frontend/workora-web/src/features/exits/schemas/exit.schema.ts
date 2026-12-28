import { z } from 'zod';
import { uuidRef } from '@workora/shared/validations/ids';
import { ExitMessages as Msg } from '../messages';

const day = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, Msg.ChooseDate);
const reason = z.string().trim().min(1, Msg.EnterReason).max(500, Msg.TooLong);

export const resignSchema = z.object({ lastWorkingDay: day, reason });
export type ResignForm = z.infer<typeof resignSchema>;

export const startExitSchema = z.object({
  employeeId: uuidRef(Msg.ChooseEmployee),
  type: z.union([z.literal(1), z.literal(2)]),
  lastWorkingDay: day,
  reason,
});
export type StartExitForm = z.infer<typeof startExitSchema>;
