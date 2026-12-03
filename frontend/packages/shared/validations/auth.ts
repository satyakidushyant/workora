import { z } from 'zod';
import { passwordRule } from './password';
import { AuthMessages } from '../constants/messages';

export const loginSchema = z.object({
  email: z.email(AuthMessages.EnterValidEmail),
  password: z.string().min(1, AuthMessages.EnterYourPassword),
});
export type LoginValues = z.infer<typeof loginSchema>;

export const forgotPasswordSchema = z.object({ email: z.email(AuthMessages.EnterValidEmail) });
export type ForgotPasswordValues = z.infer<typeof forgotPasswordSchema>;

export const resetPasswordSchema = z
  .object({
    newPassword: passwordRule,
    confirmPassword: z.string(),
  })
  .refine((v) => v.newPassword === v.confirmPassword, { path: ['confirmPassword'], message: AuthMessages.PasswordsDoNotMatch });
export type ResetPasswordValues = z.infer<typeof resetPasswordSchema>;
