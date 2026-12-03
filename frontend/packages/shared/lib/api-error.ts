import type { AxiosError } from 'axios';
import type { ApiResponse, FieldError } from '../types/api';

/** A failed API call, normalised from axios errors and `isSuccess: false` responses. */
export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly errorCode: string | null = null,
    readonly fieldErrors: FieldError[] = [],
    readonly data: unknown = null,
    readonly correlationId: string | null = null,
  ) {
    super(message);
    this.name = 'ApiError';
  }

  static from(error: unknown): ApiError {
    if (error instanceof ApiError) return error;
    const ax = error as AxiosError<ApiResponse<unknown>>;
    if (ax?.isAxiosError) {
      const body = ax.response?.data;
      const status = ax.response?.status ?? 0;
      const message =
        (body && typeof body === 'object' && body.message) ||
        (status === 0 ? 'Cannot reach the server. Check your connection.' : `Request failed (${status}).`);
      return new ApiError(
        message,
        status,
        body?.errorCode ?? null,
        body?.errors ?? [],
        body?.data ?? null,
        body?.correlationId ?? null,
      );
    }
    return new ApiError(error instanceof Error ? error.message : 'Unexpected error.', 0);
  }
}

/** Returns `data` of a successful response, or throws an ApiError for `isSuccess: false`. */
export function unwrap<T>(response: { data: ApiResponse<T>; status: number }): T {
  const body = response.data;
  if (!body?.isSuccess) {
    throw new ApiError(body?.message ?? 'The request failed.', response.status, body?.errorCode ?? null, body?.errors ?? [], body?.data);
  }
  return body.data as T;
}
