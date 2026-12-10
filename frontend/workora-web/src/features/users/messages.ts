import { ApiError } from '@workora/shared/lib/api-error';
import { ErrorCodes } from '@workora/shared/constants/error-codes';

/** Readable messages for the user-management errors the API returns. */
export function userErrorMessage(error: unknown): string {
  const e = ApiError.from(error);
  switch (e.errorCode) {
    case ErrorCodes.OwnerRoleOwnerOnly:
      return 'Only the organization owner can give or take away the owner (TenantAdmin) role.';
    case ErrorCodes.LastTenantAdmin:
      return 'This is the last organization admin. Make someone else a TenantAdmin first.';
    case ErrorCodes.PlanSeatCapExceeded:
      return 'Your plan has no seats left. Upgrade the subscription to add more users.';
    case ErrorCodes.CompanyAccessDenied:
      return 'You can only grant access to companies you can use yourself.';
    case ErrorCodes.SupportModeReadOnly:
      return 'Support mode is read-only.';
    default:
      return e.message;
  }
}

/** User-facing user messages: toasts and form validation. */
export const UserMessages = {
  Required: 'Required',
  EnterValidEmail: 'Enter a valid email',
  ChooseRole: 'Choose a role',
  PasswordsDoNotMatch: 'Passwords do not match',
  UserCreated: 'User created',
  LoginCreated: (name: string) => `Login created for ${name}`,
  EmployeeLinkHint: 'Their My pages (attendance, leave, expenses, pay) use this record. Leave it empty for someone who is not an employee.',
  ShareTemporaryPasswordWithThem: 'Share the temporary password with them securely; they should change it after signing in.',
  UserUpdated: 'User updated',
  RolesUpdated: 'Roles updated',
  TheyApplyFromUsersNext: 'They apply from the user’s next sign-in or token refresh.',
  CompanyAccessUpdated: 'Company access updated',
  UserDeactivated: 'User deactivated',
  UserActivated: 'User activated',
  CouldNotChangeStatus: 'Could not change the status',
  AccountUnlocked: 'Account unlocked',
  TheyCanSignInAgain: 'They can sign in again.',
  CouldNotUnlock: 'Could not unlock the account',
  Unlock: 'Unlock',
  PasswordChanged: 'Password changed',
  UsersOtherSessionsWereSigned: 'The user’s other sessions were signed out.',
} as const;
