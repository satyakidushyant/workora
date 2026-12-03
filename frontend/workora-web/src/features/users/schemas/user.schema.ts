import { z } from 'zod';
import { passwordRule } from '@workora/shared/validations/password';

export const createUserSchema = z.object({
  firstName: z.string().trim().min(1, 'Required').max(100),
  lastName: z.string().trim().min(1, 'Required').max(100),
  email: z.email('Enter a valid email'),
  password: passwordRule,
  roleId: z.number({ error: 'Choose a role' }).int().positive('Choose a role'),
});
export type CreateUserForm = z.infer<typeof createUserSchema>;

export const editUserSchema = z.object({
  firstName: z.string().trim().min(1, 'Required').max(100),
  lastName: z.string().trim().min(1, 'Required').max(100),
});
export type EditUserForm = z.infer<typeof editUserSchema>;

export const resetPasswordSchema = z
  .object({ newPassword: passwordRule, confirmPassword: z.string() })
  .refine((v) => v.newPassword === v.confirmPassword, { path: ['confirmPassword'], message: 'Passwords do not match' });
export type ResetPasswordForm = z.infer<typeof resetPasswordSchema>;
