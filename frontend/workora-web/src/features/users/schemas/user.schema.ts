import { z } from 'zod';
import { optionalUuidRef, uuidRef } from '@workora/shared/validations/ids';
import { passwordRule } from '@workora/shared/validations/password';
import { UserMessages } from '@/features/users/messages';

export const createUserSchema = z.object({
  firstName: z.string().trim().min(1, UserMessages.Required).max(100),
  lastName: z.string().trim().min(1, UserMessages.Required).max(100),
  email: z.email(UserMessages.EnterValidEmail),
  password: passwordRule,
  roleId: uuidRef(UserMessages.ChooseRole),
  employeeId: z.guid().optional(),
});
export type CreateUserForm = z.infer<typeof createUserSchema>;

export const editUserSchema = z.object({
  firstName: z.string().trim().min(1, UserMessages.Required).max(100),
  lastName: z.string().trim().min(1, UserMessages.Required).max(100),
  employeeId: optionalUuidRef,
});
export type EditUserForm = z.infer<typeof editUserSchema>;

export const resetPasswordSchema = z
  .object({ newPassword: passwordRule, confirmPassword: z.string() })
  .refine((v) => v.newPassword === v.confirmPassword, { path: ['confirmPassword'], message: UserMessages.PasswordsDoNotMatch });
export type ResetPasswordForm = z.infer<typeof resetPasswordSchema>;
