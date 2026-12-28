import { z } from 'zod';
import { uuidRef } from '@workora/shared/validations/ids';
import { SalaryRevisionMessages as Msg } from '../messages';

export const proposeRevisionSchema = z.object({
  employeeId: uuidRef(Msg.ChooseEmployee),
  kind: z.union([z.literal(1), z.literal(2)]),
  value: z.number({ error: Msg.EnterChange }).refine((v) => v !== 0, Msg.EnterChange),
  effectiveFrom: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, Msg.ChooseDate),
  reason: z.string().trim().min(1, Msg.EnterReason).max(500, Msg.TooLong),
  newStructureId: z.number().int().positive().nullable(),
}).refine((v) => v.kind !== 1 || (v.value >= -50 && v.value <= 100), { path: ['value'], message: Msg.PercentRange });

export type ProposeRevisionForm = z.infer<typeof proposeRevisionSchema>;
