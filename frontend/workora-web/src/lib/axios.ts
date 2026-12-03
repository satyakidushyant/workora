import axios, { AxiosError, type AxiosRequestConfig, type InternalAxiosRequestConfig } from 'axios';
import { ApiError } from '@/lib/api-error';
import { clearDataCache, navigate } from '@/lib/navigation';
import { ErrorCodes } from '@/constants/error-codes';
import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';
import { toast } from '@/store/toast.store';
import type { ApiResponse } from '@/types/api';

declare module 'axios' {
  interface AxiosRequestConfig {
    /** Do not try a token refresh on 401 (session endpoints). */
    skipAuthRefresh?: boolean;
    /** Do not show the generic error toast; the caller handles the error. */
    silent?: boolean;
    /** Send an Idempotency-Key header (payroll run, bulk import, loan disbursal). */
    idempotent?: boolean;
    _retried?: boolean;
  }
}

export const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? 'http://localhost:5199';

/** The only HTTP client of the app (Comprehensive Docs §8.2). Backend calls use `/api/v1/...` paths. */
export const api = axios.create({ baseURL: API_BASE_URL, timeout: 30_000 });

/** Options for calls to the Next.js session route handlers (`/api/session/*`, same origin). */
export const sessionCall: AxiosRequestConfig = { baseURL: '', skipAuthRefresh: true, silent: true };

api.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const token = useSessionStore.getState().accessToken;
  if (token) config.headers.set('Authorization', `Bearer ${token}`);

  // Tenant headers only in platform support mode, and never on the session route handlers.
  const support = useSupportModeStore.getState();
  const isBackendCall = config.baseURL !== '';
  if (support.active && support.target && isBackendCall) {
    config.headers.set('X-Tenant-Id', support.target.tenantUuid);
    config.headers.set('X-Support-Reason', support.target.reason);
    if (support.target.companyUuid) config.headers.set('X-Company-Id', support.target.companyUuid);
  }

  if (config.idempotent) config.headers.set('Idempotency-Key', crypto.randomUUID());
  return config;
});

let refreshInFlight: Promise<string> | null = null;

/** Gets a new access token from the session cookie. Concurrent callers share one request. */
export function refreshAccessToken(): Promise<string> {
  refreshInFlight ??= api
    .post<ApiResponse<{ accessToken: string }>>('/api/session/refresh', undefined, sessionCall)
    .then((res) => {
      const token = res.data.data?.accessToken;
      if (!res.data.isSuccess || !token) throw new ApiError(res.data.message ?? 'Session expired.', 401);
      useSessionStore.getState().setToken(token);
      return token;
    })
    .finally(() => {
      refreshInFlight = null;
    });
  return refreshInFlight;
}

/** Clears the session everywhere and goes to the login page. */
export async function signOut(reason?: string) {
  useSessionStore.getState().clear();
  useSupportModeStore.getState().exit();
  clearDataCache();
  try {
    await api.post('/api/session/logout', undefined, sessionCall);
  } catch {
    // Cookies are cleared by the route handler even when the backend call fails.
  }
  const query = reason ? `?reason=${encodeURIComponent(reason)}` : '';
  if (typeof window !== 'undefined') window.location.assign(`/login${query}`);
}

const isTenantAdmin = () => useSessionStore.getState().me?.roles.includes('TenantAdmin') ?? false;

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ApiResponse<unknown>>) => {
    const config = error.config;
    const status = error.response?.status ?? 0;
    const code = error.response?.data?.errorCode ?? null;
    const apiError = ApiError.from(error);

    if (status === 401 && config && !config.skipAuthRefresh) {
      if (code === ErrorCodes.TenantCancelled || code === ErrorCodes.TenantNotFound) {
        await signOut(apiError.message);
        throw apiError;
      }
      if (!config._retried) {
        config._retried = true;
        try {
          await refreshAccessToken();
          return api(config);
        } catch {
          await signOut('Your session has expired. Please sign in again.');
          throw apiError;
        }
      }
      await signOut('Your session has expired. Please sign in again.');
      throw apiError;
    }

    if (config?.silent) throw apiError;

    switch (true) {
      case status === 402:
        useSessionStore.getState().setReadOnlyNotice(true);
        toast.warning('Your subscription has ended', 'The organization is read-only until the subscription is renewed.');
        break;
      case status === 403 && code === ErrorCodes.TenantSuspended:
        if (isTenantAdmin()) navigate('/app/billing-status');
        else await signOut(apiError.message);
        break;
      case status === 403 && code === ErrorCodes.ModuleNotLicensed:
        navigate('/app/not-licensed');
        break;
      case status === 403 && code === ErrorCodes.SupportModeReadOnly:
        toast.warning('Support mode is read-only', 'Re-open the organization with write access to make changes.');
        break;
      case status === 403 && code === ErrorCodes.SensitiveDataRestricted:
        toast.warning('Sensitive data is hidden in support mode');
        break;
      case status === 403 && code === ErrorCodes.CompanyAccessDenied:
        await signOut('You no longer have access to this company. Please sign in again.');
        break;
      case status === 403:
        toast.error("You don't have access to this action");
        break;
      case status === 429:
        toast.warning('Too many requests', 'Please wait a moment and try again.');
        break;
      case status >= 500:
        toast.error('Something went wrong on our side', apiError.correlationId ? `Reference: ${apiError.correlationId}` : undefined);
        break;
      case status === 0:
        toast.error('Cannot reach the server', 'Check your connection and try again.');
        break;
    }

    throw apiError;
  },
);
