import { z } from 'zod';
import { PayheadMessages as Msg, StatutoryCodes } from '../messages';

export const payheadSchema = z.object({
  code: z.string().trim().min(1, Msg.EnterCode).max(20).regex(/^[A-Za-z0-9_]+$/, Msg.CodeCharacters)
    .refine((c) => c.toUpperCase() !== 'BASIC', Msg.BasicReserved),
  name: z.string().trim().min(1, Msg.EnterName).max(100),
  type: z.number().int().min(1).max(2),
  category: z.number().int().min(1).max(4),
  calculationType: z.number().int().min(1).max(3),
  defaultValue: z.number({ message: Msg.ZeroOrMore }).min(0, Msg.ZeroOrMore).max(10_000_000),
  isTaxable: z.boolean(),
}).superRefine((v, ctx) => {
  if (v.calculationType !== 1 && v.defaultValue > 100) ctx.addIssue({ code: 'custom', path: ['defaultValue'], message: Msg.PercentTooLarge });
  const code = v.code.trim().toUpperCase();
  if ((StatutoryCodes as readonly string[]).includes(code) && v.type !== 2) ctx.addIssue({ code: 'custom', path: ['type'], message: Msg.StatutoryIsDeduction(code) });
  if (v.category === 3 && v.type !== 1) ctx.addIssue({ code: 'custom', path: ['type'], message: Msg.ReimbursementIsEarning });
});
export type PayheadForm = z.infer<typeof payheadSchema>;
