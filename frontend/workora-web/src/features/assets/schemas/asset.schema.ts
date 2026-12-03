import { z } from 'zod';

const optionalText = (max: number) => z.string().trim().max(max).optional().or(z.literal(''));

export const assetSchema = z.object({
  name: z.string().trim().min(1, 'Enter a name').max(150),
  assetTag: z.string().trim().min(1, 'Enter the asset tag').max(50)
    .regex(/^[A-Za-z0-9][A-Za-z0-9._/-]*$/, 'Use letters, digits, dots, dashes or slashes'),
  category: z.string().trim().min(1, 'Enter a category').max(100),
  serialNumber: optionalText(100),
  purchaseCost: z.number({ error: 'Enter a number' }).min(0, 'Cannot be negative').max(100_000_000).optional(),
  purchaseDate: z.string().optional().or(z.literal('')),
  notes: optionalText(500),
});
export type AssetForm = z.infer<typeof assetSchema>;

export const assignSchema = z.object({
  employeeId: z.number({ error: 'Choose an employee' }).int().positive('Choose an employee'),
  assignedDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Enter the date'),
  notes: optionalText(500),
});
export type AssignForm = z.infer<typeof assignSchema>;

export const returnSchema = z.object({
  returnedDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Enter the date'),
  condition: optionalText(500),
  needsRepair: z.boolean(),
}).refine((v) => !v.needsRepair || !!v.condition?.trim(), { path: ['condition'], message: 'Say what needs repairing' });
export type ReturnForm = z.infer<typeof returnSchema>;
