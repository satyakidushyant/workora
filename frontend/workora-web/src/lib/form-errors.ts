import type { FieldValues, Path, UseFormSetError } from 'react-hook-form';
import { ApiError } from '@/lib/api-error';

/**
 * Maps server validation errors (`errors[{field, message}]`) onto form fields; returns a message for the
 * form-level alert when the error is not about a specific field.
 */
export function applyServerErrors<T extends FieldValues>(error: unknown, setError: UseFormSetError<T>, fields: readonly string[]): string | null {
  const apiError = ApiError.from(error);
  let unmatched = false;
  for (const fe of apiError.fieldErrors) {
    const name = fields.find((f) => f.toLowerCase() === fe.field?.toLowerCase());
    if (name) setError(name as Path<T>, { type: 'server', message: fe.message });
    else unmatched = true;
  }
  return apiError.fieldErrors.length === 0 || unmatched ? apiError.message : null;
}
