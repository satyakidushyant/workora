import { ApiError } from '@workora/shared/lib/api-error';
import { ErrorCodes } from '@workora/shared/constants/error-codes';

export function roleErrorMessage(error: unknown): string {
  const e = ApiError.from(error);
  switch (e.errorCode) {
    case ErrorCodes.RoleNotEditable:
      return 'System roles can’t be changed. Clone the role to make your own version.';
    case ErrorCodes.PermissionNotAssignable:
      return 'Some permissions are reserved for Workora staff and can’t be given to organization roles.';
    case ErrorCodes.LastTenantAdmin:
      return 'This change would leave the organization without an admin.';
    default:
      return e.message;
  }
}

/** User-facing role messages: toasts and form validation. */
export const RoleMessages = {
  AtLeast2Characters: 'At least 2 characters',
  RoleCreated: 'Role created',
  PermissionsSaved: 'Permissions saved',
  UsersGetThemAtTheir: 'Users get them at their next sign-in or token refresh.',
  RoleUpdated: 'Role updated',
  RoleCloned: 'Role cloned',
  CouldNotDeleteRole: 'Could not delete the role',
  RoleDeleted: 'Role deleted',
} as const;
