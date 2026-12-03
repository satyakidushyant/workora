import { z } from 'zod';
import { SelfServiceMessages } from '@/features/my/messages';

const time = z.string().regex(/^([01]\d|2[0-3]):[0-5]\d$/, SelfServiceMessages.EnterTime);

export const correctionSchema = z
  .object({
    checkIn: z.union([time, z.literal('')]),
    checkOut: z.union([time, z.literal('')]),
    outNextDay: z.boolean(),
    reason: z.string().trim().min(1, SelfServiceMessages.Required).max(500),
  })
  .superRefine((v, ctx) => {
    if (!v.checkIn && !v.checkOut) ctx.addIssue({ code: 'custom', path: ['checkIn'], message: SelfServiceMessages.EnterCheckInOrCheck });
    if (v.checkIn && v.checkOut && !v.outNextDay && v.checkOut <= v.checkIn) {
      ctx.addIssue({ code: 'custom', path: ['checkOut'], message: SelfServiceMessages.MustBeAfterCheckIn });
    }
  });
export type CorrectionForm = z.infer<typeof correctionSchema>;

export const profileSchema = z.object({
  phone: z.union([z.string().trim().regex(/^\+?[0-9 ()-]{6,20}$/, SelfServiceMessages.EnterValidPhoneNumber), z.literal('')]),
  address: z.string().trim().max(500),
});
export type ProfileForm = z.infer<typeof profileSchema>;

/** Same rules as the server: 8+ characters with upper, lower, digit and symbol. */
export const passwordSchema = z
  .object({
    oldPassword: z.string().min(1, SelfServiceMessages.EnterYourCurrentPassword),
    newPassword: z
      .string()
      .min(8, SelfServiceMessages.AtLeast8Characters)
      .regex(/[A-Z]/, SelfServiceMessages.AddUppercaseLetter)
      .regex(/[a-z]/, SelfServiceMessages.AddLowercaseLetter)
      .regex(/[0-9]/, SelfServiceMessages.AddDigit)
      .regex(/[^a-zA-Z0-9]/, SelfServiceMessages.AddSymbol),
    confirm: z.string(),
  })
  .superRefine((v, ctx) => {
    if (v.confirm !== v.newPassword) ctx.addIssue({ code: 'custom', path: ['confirm'], message: SelfServiceMessages.DoesNotMatchNewPassword });
    if (v.newPassword && v.newPassword === v.oldPassword) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: SelfServiceMessages.ChooseDifferentPassword });
  });
export type PasswordForm = z.infer<typeof passwordSchema>;
