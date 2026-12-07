import { z } from 'zod';
import { PayrollMessages } from '@/features/payroll/messages';
import { offCycleTotals } from '../format';

const amount = (label: string) => z.number({ error: PayrollMessages.Enter(label) });

export const runSchema = z.object({
  month: z.string().regex(/^\d{4}-\d{2}$/, PayrollMessages.ChooseMonth),
});
export type RunForm = z.infer<typeof runSchema>;

export const componentSchema = z
  .object({
    name: z.string().trim().min(1, PayrollMessages.Required).max(100),
    code: z.string().trim().min(1, PayrollMessages.Required).max(20).regex(/^[A-Za-z0-9_]+$/, PayrollMessages.LettersDigitsAndOnly)
      .refine((c) => c.toUpperCase() !== 'BASIC', PayrollMessages.BASICIsBasicSalary),
    type: z.union([z.literal(1), z.literal(2)]),
    calculationType: z.union([z.literal(1), z.literal(2), z.literal(3), z.literal(4)]),
    defaultValue: amount('a value').min(0, PayrollMessages.CannotBeNegative),
    isTaxable: z.boolean(),
    formula: z.string().trim().max(300, PayrollMessages.FormulaTooLong).nullish(),
    isPfWage: z.boolean().optional(),
    isEsiWage: z.boolean().optional(),
  })
  .superRefine((c, ctx) => {
    if ((c.calculationType === 2 || c.calculationType === 3) && c.defaultValue > 100) ctx.addIssue({ code: 'custom', path: ['defaultValue'], message: PayrollMessages.AtMost100 });
    if (c.calculationType === 4 && !c.formula) ctx.addIssue({ code: 'custom', path: ['formula'], message: PayrollMessages.EnterFormula });
  });

export const structureSchema = z
  .object({
    name: z.string().trim().min(1, PayrollMessages.Required).max(150),
    description: z.string().trim().max(500).optional(),
    components: z.array(componentSchema),
  })
  .superRefine((v, ctx) => {
    const seen = new Map<string, number>();
    v.components.forEach((c, i) => {
      const code = c.code.trim().toUpperCase();
      if (!code) return;
      if (seen.has(code)) ctx.addIssue({ code: 'custom', path: ['components', i, 'code'], message: PayrollMessages.AlreadyUsedAbove });
      else seen.set(code, i);
    });
  });
export type StructureForm = z.infer<typeof structureSchema>;

export const salarySchema = z.object({
  salaryStructureId: z.number({ error: PayrollMessages.ChooseStructure }).int().positive(PayrollMessages.ChooseStructure),
  baseSalary: amount('the monthly basic').positive(PayrollMessages.MustBeAboveZero).max(99_999_999, PayrollMessages.TooLarge),
  effectiveFrom: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, PayrollMessages.ChooseDate),
});
export type SalaryForm = z.infer<typeof salarySchema>;

export const offCycleSchema = z
  .object({
    runId: z.number({ error: PayrollMessages.ChooseLockedMonth }).int().positive(PayrollMessages.ChooseLockedMonth),
    reason: z.string().trim().min(1, PayrollMessages.Required).max(500),
    lines: z.array(z.object({
      employeeId: z.number({ error: PayrollMessages.ChooseEmployee }).int().positive(PayrollMessages.ChooseEmployee),
      name: z.string().trim().min(1, PayrollMessages.Required).max(100),
      type: z.union([z.literal(1), z.literal(2)]),
      amount: amount('the amount').positive(PayrollMessages.MustBeAboveZero).max(100_000_000, PayrollMessages.TooLarge),
    })).min(1, PayrollMessages.AddAdjustment).max(500),
  })
  .superRefine((v, ctx) => {
    for (const id of offCycleTotals(v.lines).belowZero) {
      const i = v.lines.map((l) => l.employeeId).lastIndexOf(id);
      ctx.addIssue({ code: 'custom', path: ['lines', i, 'amount'], message: PayrollMessages.NetBelowZero('this employee') });
    }
  });
export type OffCycleForm = z.infer<typeof offCycleSchema>;
