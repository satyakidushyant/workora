import { z } from 'zod';

const time = z.string().regex(/^([01]\d|2[0-3]):[0-5]\d$/, 'Enter a time');

export const correctionSchema = z
  .object({
    checkIn: z.union([time, z.literal('')]),
    checkOut: z.union([time, z.literal('')]),
    outNextDay: z.boolean(),
    reason: z.string().trim().min(1, 'Required').max(500),
  })
  .superRefine((v, ctx) => {
    if (!v.checkIn && !v.checkOut) ctx.addIssue({ code: 'custom', path: ['checkIn'], message: 'Enter the check-in or the check-out time' });
    if (v.checkIn && v.checkOut && !v.outNextDay && v.checkOut <= v.checkIn) {
      ctx.addIssue({ code: 'custom', path: ['checkOut'], message: 'Must be after the check-in. Tick "Next day" for a night shift' });
    }
  });
export type CorrectionForm = z.infer<typeof correctionSchema>;

export const profileSchema = z.object({
  phone: z.union([z.string().trim().regex(/^\+?[0-9 ()-]{6,20}$/, 'Enter a valid phone number'), z.literal('')]),
  address: z.string().trim().max(500),
});
export type ProfileForm = z.infer<typeof profileSchema>;

/** Same rules as the server: 8+ characters with upper, lower, digit and symbol. */
export const passwordSchema = z
  .object({
    oldPassword: z.string().min(1, 'Enter your current password'),
    newPassword: z
      .string()
      .min(8, 'At least 8 characters')
      .regex(/[A-Z]/, 'Add an uppercase letter')
      .regex(/[a-z]/, 'Add a lowercase letter')
      .regex(/[0-9]/, 'Add a digit')
      .regex(/[^a-zA-Z0-9]/, 'Add a symbol'),
    confirm: z.string(),
  })
  .superRefine((v, ctx) => {
    if (v.confirm !== v.newPassword) ctx.addIssue({ code: 'custom', path: ['confirm'], message: 'Does not match the new password' });
    if (v.newPassword && v.newPassword === v.oldPassword) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: 'Choose a different password' });
  });
export type PasswordForm = z.infer<typeof passwordSchema>;
