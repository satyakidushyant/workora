import { ApiError } from '@workora/shared/lib/api-error';

/** Server message for a failed write; a refused delete usually means the record is still in use. */
export function setupErrorMessage(error: unknown, action: 'save' | 'delete' = 'save'): string {
  const e = ApiError.from(error);
  if (action === 'delete' && (e.status === 409 || e.status >= 500)) {
    return 'It is still in use (by employees, designations or sub-departments). Move those first.';
  }
  return e.message;
}
