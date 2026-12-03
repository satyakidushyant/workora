import { z } from 'zod';

const amount = (label: string) => z.number({ error: `Enter ${label}` });

export const runSchema = z.object({
  month: z.string().regex(/^\d{4}-\d{2}$/, 'Choose a month'),
});
export type RunForm = z.infer<typeof runSchema>;

export const componentSchema = z
  .object({
    name: z.string().trim().min(1, 'Required').max(100),
    code: z.string().trim().min(1, 'Required').max(20).regex(/^[A-Za-z0-9_]+$/, 'Letters, digits and _ only')
      .refine((c) => c.toUpperCase() !== 'BASIC', 'BASIC is the basic salary'),
    type: z.union([z.literal(1), z.literal(2)]),
    calculationType: z.union([z.literal(1), z.literal(2), z.literal(3)]),
    defaultValue: amount('a value').min(0, 'Cannot be negative'),
    isTaxable: z.boolean(),
  })
  .superRefine((c, ctx) => {
    if (c.calculationType !== 1 && c.defaultValue > 100) ctx.addIssue({ code: 'custom', path: ['defaultValue'], message: 'At most 100%' });
  });

export const structureSchema = z
  .object({
    name: z.string().trim().min(1, 'Required').max(150),
    description: z.string().trim().max(500).optional(),
    components: z.array(componentSchema),
  })
  .superRefine((v, ctx) => {
    const seen = new Map<string, number>();
    v.components.forEach((c, i) => {
      const code = c.code.trim().toUpperCase();
      if (!code) return;
      if (seen.has(code)) ctx.addIssue({ code: 'custom', path: ['components', i, 'code'], message: 'Already used above' });
      else seen.set(code, i);
    });
  });
export type StructureForm = z.infer<typeof structureSchema>;

export const salarySchema = z.object({
  salaryStructureId: z.number({ error: 'Choose a structure' }).int().positive('Choose a structure'),
  baseSalary: amount('the monthly basic').positive('Must be above zero').max(99_999_999, 'Too large'),
  effectiveFrom: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Choose a date'),
});
export type SalaryForm = z.infer<typeof salarySchema>;
