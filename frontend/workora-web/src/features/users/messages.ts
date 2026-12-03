import { ApiError } from '@workora/shared/lib/api-error';
import { ErrorCodes } from '@workora/shared/constants/error-codes';

/** Readable messages for the user-management errors the API returns. */
export function userErrorMessage(error: unknown): string {
  const e = ApiError.from(error);
  switch (e.errorCode) {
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
