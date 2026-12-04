import { z } from 'zod';
import { datesProblem } from '../format';
import { FinancialYearMessages as Msg } from '../messages';

const date = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, Msg.Required);

export const financialYearSchema = z.object({
  name: z.string().trim().max(50, Msg.NameTooLong),
  startDate: date,
  endDate: date,
  makeCurrent: z.boolean(),
}).superRefine((v, ctx) => {
  const problem = datesProblem(v.startDate, v.endDate);
  if (problem) ctx.addIssue({ code: 'custom', path: [problem.field], message: problem.message });
});
export type FinancialYearForm = z.infer<typeof financialYearSchema>;
