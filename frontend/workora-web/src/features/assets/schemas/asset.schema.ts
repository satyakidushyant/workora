import { z } from 'zod';
import { uuidRef } from '@workora/shared/validations/ids';
import { AssetMessages } from '@/features/assets/messages';

const optionalText = (max: number) => z.string().trim().max(max).optional().or(z.literal(''));

export const assetSchema = z.object({
  name: z.string().trim().min(1, AssetMessages.EnterName).max(150),
  assetTag: z.string().trim().min(1, AssetMessages.EnterAssetTag).max(50)
    .regex(/^[A-Za-z0-9][A-Za-z0-9._/-]*$/, AssetMessages.UseLettersDigitsDotsDashes),
  category: z.string().trim().min(1, AssetMessages.EnterCategory).max(100),
  serialNumber: optionalText(100),
  purchaseCost: z.number({ error: AssetMessages.EnterNumber }).min(0, AssetMessages.CannotBeNegative).max(100_000_000).optional(),
  purchaseDate: z.string().optional().or(z.literal('')),
  notes: optionalText(500),
});
export type AssetForm = z.infer<typeof assetSchema>;

export const assignSchema = z.object({
  employeeId: uuidRef(AssetMessages.ChooseEmployee),
  assignedDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, AssetMessages.EnterDate),
  notes: optionalText(500),
});
export type AssignForm = z.infer<typeof assignSchema>;

export const returnSchema = z.object({
  returnedDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, AssetMessages.EnterDate),
  condition: optionalText(500),
  needsRepair: z.boolean(),
}).refine((v) => !v.needsRepair || !!v.condition?.trim(), { path: ['condition'], message: AssetMessages.SayWhatNeedsRepairing });
export type ReturnForm = z.infer<typeof returnSchema>;

export const sendToRepairSchema = z.object({
  sentDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, AssetMessages.EnterDate),
  issue: z.string().trim().min(1, AssetMessages.SayWhatIsWrong).max(500),
  vendor: optionalText(150),
});
export type SendToRepairForm = z.infer<typeof sendToRepairSchema>;

export const repairedSchema = z.object({
  returnedDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, AssetMessages.EnterDate),
  vendor: optionalText(150),
  cost: z.number({ error: AssetMessages.EnterNumber }).min(0, AssetMessages.CannotBeNegative).max(100_000_000, AssetMessages.EnterCostUpTo).optional(),
  notes: optionalText(500),
});
export type RepairedForm = z.infer<typeof repairedSchema>;
