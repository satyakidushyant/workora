import axios, { AxiosError, type AxiosRequestConfig, type InternalAxiosRequestConfig } from 'axios';
import { ApiError } from './api-error';
import { clearDataCache } from './navigation';
import { ErrorCodes } from '../constants/error-codes';
import { useSessionStore, type SupportSession } from '../store/session.store';
import { toast } from '../store/toast.store';
import type { ApiResponse } from '../types/api';
import { CommonMessages } from '../constants/messages';

/** Tenant context for one request made by platform staff (support access, MultiTenancy_Architecture §8). */
export interface SupportTarget {
  tenantUuid: string;
  reason: string;
  companyUuid?: string | null;
  /** Sends X-Support-Write: the staff member chose to allow changes (FR-AC.5a). */
  allowChanges?: boolean;
}

declare module 'axios' {
  interface AxiosRequestConfig {
    /** Do not try a token refresh on 401 (session endpoints). */
    skipAuthRefresh?: boolean;
    /** Do not show the generic error toast; the caller handles the error. */
    silent?: boolean;
    /** Send an Idempotency-Key header (payroll run, bulk import, loan disbursal). */
    idempotent?: boolean;
    /** Act inside this organization (sends X-Tenant-Id and X-Support-Reason). In the portal, set for every call of a support session. */
    support?: SupportTarget;
    _retried?: boolean;
  }
}

/** App-specific reactions to some errors. Each app calls `configureApi` once at start-up. */
interface ApiHooks {
  /** 403 MODULE_NOT_LICENSED. Default: a warning toast. */
  onModuleNotLicensed: () => void;
  /** 403 TENANT_SUSPENDED. Default: sign out with the server message. */
  onTenantSuspended: (message: string) => void;
}

const hooks: ApiHooks = {
  onModuleNotLicensed: () => toast.warning(CommonMessages.ThisModuleIsNotPart),
  onTenantSuspended: (message) => void signOut(message),
};

export function configureApi(overrides: Partial<ApiHooks>) {
  Object.assign(hooks, overrides);
}

export const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? 'http://localhost:5199';

/** The only HTTP client of both apps (Comprehensive Docs §8.2). Backend calls use `/api/v1/...` paths. */
export const api = axios.create({ baseURL: API_BASE_URL, timeout: 30_000 });

/** Options for calls to the app's own session route handlers (`/api/session/*`, same origin). */
export const sessionCall: AxiosRequestConfig = { baseURL: '', skipAuthRefresh: true, silent: true };

api.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const token = useSessionStore.getState().accessToken;
  if (token) config.headers.set('Authorization', `Bearer ${token}`);

  // Tenant headers only on support requests (one call in the admin panel, every call of a portal support session),
  // and never on the session route handlers.
  if (config.baseURL !== '') config.support ??= useSessionStore.getState().support ?? undefined;
  if (config.support && config.baseURL !== '') {
    config.headers.set('X-Tenant-Id', config.support.tenantUuid);
    config.headers.set('X-Support-Reason', config.support.reason);
    if (config.support.companyUuid) config.headers.set('X-Company-Id', config.support.companyUuid);
    if (config.support.allowChanges) config.headers.set('X-Support-Write', 'true');
  }

  if (config.idempotent) config.headers.set('Idempotency-Key', crypto.randomUUID());
  return config;
});

let refreshInFlight: Promise<string> | null = null;

/** Gets a new access token from the session cookie. Concurrent callers share one request. */
export function refreshAccessToken(): Promise<string> {
  refreshInFlight ??= api
    .post<ApiResponse<{ accessToken: string; support?: SupportSession | null }>>('/api/session/refresh', undefined, sessionCall)
    .then((res) => {
      const token = res.data.data?.accessToken;
      if (!res.data.isSuccess || !token) throw new ApiError(res.data.message ?? 'Session expired.', 401);
      useSessionStore.getState().setToken(token);
      useSessionStore.getState().setSupport(res.data.data?.support ?? null);
      return token;
    })
    .finally(() => {
      refreshInFlight = null;
    });
  return refreshInFlight;
}

/** Ends this browser's push subscription, so the next person to sign in here does not get the last one's notifications. */
async function endPush() {
  try {
    if (typeof navigator === 'undefined' || !('serviceWorker' in navigator)) return;
    const reg = await navigator.serviceWorker.getRegistration('/');
    const sub = await reg?.pushManager?.getSubscription();
    await sub?.unsubscribe();
  } catch {
    // Signing out never waits on push.
  }
}

/** Clears the session everywhere and goes to the login page. */
export async function signOut(reason?: string) {
  await Promise.race([endPush(), new Promise((resolve) => setTimeout(resolve, 1500))]);
  useSessionStore.getState().clear();
  clearDataCache();
  try {
    await api.post('/api/session/logout', undefined, sessionCall);
  } catch {
    // Cookies are cleared by the route handler even when the backend call fails.
  }
  const query = reason ? `?reason=${encodeURIComponent(reason)}` : '';
  if (typeof window !== 'undefined') window.location.assign(`/login${query}`);
}

const warnedDeprecated = new Set<string>();

/** In development, warns once per route that the API is retiring (Deprecation / Sunset headers, NFR-SEC.9). */
function warnIfDeprecated(response: { headers: Record<string, unknown>; config: { method?: string; url?: string } }) {
  if (process.env.NODE_ENV === 'production' || !response.headers['deprecation']) return;
  const key = `${(response.config.method ?? 'get').toUpperCase()} ${response.config.url ?? ''}`;
  if (warnedDeprecated.has(key)) return;
  warnedDeprecated.add(key);
  console.warn(`[workora] ${key} is deprecated; it stops working on ${String(response.headers['sunset'] ?? 'a date to be announced')}.`,
    response.headers['link'] ? `Successor: ${String(response.headers['link'])}` : '');
}

api.interceptors.response.use(
  (response) => {
    warnIfDeprecated(response);
    return response;
  },
  async (error: AxiosError<ApiResponse<unknown>>) => {
    const config = error.config;
    const status = error.response?.status ?? 0;
    const code = error.response?.data?.errorCode ?? null;
    const apiError = ApiError.from(error);

    if (status === 401 && config && !config.skipAuthRefresh) {
      if (code === ErrorCodes.TenantCancelled || code === ErrorCodes.TenantNotFound) {
        if (!config.support) await signOut(apiError.message);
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
        toast.warning(CommonMessages.SubscriptionHasEnded, CommonMessages.OrganizationIsReadOnlyUntil);
        break;
      case status === 403 && code === ErrorCodes.TenantSuspended:
        if (config?.support) toast.warning(CommonMessages.ThisOrganizationIsSuspended);
        else hooks.onTenantSuspended(apiError.message);
        break;
      case status === 403 && code === ErrorCodes.ModuleNotLicensed:
        hooks.onModuleNotLicensed();
        break;
      case status === 403 && code === ErrorCodes.SupportModeReadOnly:
        toast.warning(CommonMessages.SupportAccessIsReadOnly);
        break;
      case status === 403 && code === ErrorCodes.SensitiveDataRestricted:
        toast.warning(CommonMessages.SensitiveDataIsHiddenIn);
        break;
      case status === 403 && code === ErrorCodes.CompanyAccessDenied:
        if (config?.support) toast.error(CommonMessages.ThatCompanyIsNotPart);
        else await signOut('You no longer have access to this company. Please sign in again.');
        break;
      case status === 403:
        toast.error(CommonMessages.YouDontHaveAccessTo);
        break;
      case status === 429:
        toast.warning(CommonMessages.TooManyRequests, CommonMessages.PleaseWaitMomentAndTry);
        break;
      case status >= 500:
        toast.error(CommonMessages.SomethingWentWrongOnOur, apiError.correlationId ? CommonMessages.Reference(apiError.correlationId) : undefined);
        break;
      case status === 0:
        toast.error(CommonMessages.CannotReachServer, CommonMessages.CheckYourConnectionAndTry);
        break;
    }

    throw apiError;
  },
);
