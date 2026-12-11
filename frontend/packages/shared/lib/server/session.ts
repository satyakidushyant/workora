import 'server-only';
import { NextResponse, type NextRequest } from 'next/server';
import { CommonMessages } from '../../constants/messages';

/**
 * Session route handlers (BFF, Comprehensive Docs §5.1), shared by both apps. Each app has its own cookie
 * names, so a browser can be signed in to the admin panel and the tenant portal at the same time
 * (cookies are per host, not per port).
 */
const REFRESH_MAX_AGE = 60 * 60 * 24 * 7;
/** A support session in the portal lasts at most a working day (FR-AC.5). */
const SUPPORT_MAX_AGE = 60 * 60 * 8;
const apiBase = () => (process.env.API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? 'http://localhost:5199').replace(/\/$/, '');

interface BackendBody<T> { isSuccess: boolean; data: T | null; message?: string | null; errorCode?: string | null; errors?: unknown }
interface BackendResult<T> { status: number; body: BackendBody<T> | null }

export interface TokenPair { accessToken: string; refreshToken: string; expiresIn: number }

/** The organization a Workora staff member has open in the portal (FR-AC.5). Kept in an httpOnly cookie. */
export interface SupportSession {
  tenantUuid: string;
  tenantName: string;
  reason: string;
  allowChanges: boolean;
  companyUuid: string | null;
}

interface SupportStart extends TokenPair { tenantUuid: string; tenantName: string; companyUuid: string | null; reason: string; allowChanges: boolean }

const encodeSupport = (s: SupportSession) => Buffer.from(JSON.stringify(s), 'utf8').toString('base64url');
/** Reads the support cookie; anything malformed counts as no support session. */
export function decodeSupport(value: string | undefined): SupportSession | null {
  if (!value) return null;
  try {
    const s = JSON.parse(Buffer.from(value, 'base64url').toString('utf8')) as SupportSession;
    return isUuid(s.tenantUuid) && typeof s.reason === 'string' && s.reason.length > 0 && (s.companyUuid === null || isUuid(s.companyUuid))
      ? { tenantUuid: s.tenantUuid, tenantName: String(s.tenantName ?? ''), reason: s.reason, allowChanges: s.allowChanges === true, companyUuid: s.companyUuid }
      : null;
  } catch {
    return null;
  }
}

/**
 * Calls the backend from the server. Never forwards cookies; the bearer token only when `forwardAuth`.
 * The browser's address and user agent always go along, so sessions show the real device.
 */
export async function backend<T>(path: string, body: unknown, request?: NextRequest, forwardAuth = true): Promise<BackendResult<T>> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' };
  const auth = forwardAuth ? request?.headers.get('authorization') : null;
  if (auth) headers.Authorization = auth;
  // Only the address the nearest proxy (or Next itself) saw: earlier entries come from the browser and can't be trusted.
  const forwardedFor = request?.headers.get('x-forwarded-for')?.split(',').map((a) => a.trim()).filter(Boolean).at(-1);
  if (forwardedFor) headers['X-Forwarded-For'] = forwardedFor;
  // The browser's own user agent, so the API can show which device a session is (FR-03.6).
  const userAgent = request?.headers.get('user-agent');
  if (userAgent) headers['X-Client-User-Agent'] = userAgent.slice(0, 512);
  try {
    const res = await fetch(`${apiBase()}${path}`, { method: 'POST', headers, body: JSON.stringify(body), cache: 'no-store' });
    const text = await res.text();
    return { status: res.status, body: text ? JSON.parse(text) : null };
  } catch {
    return { status: 503, body: { isSuccess: false, data: null, message: CommonMessages.WorkoraAPIIsNotReachable } };
  }
}

/** Reads `utype` from the access token. Used to keep accounts in their own app; the API still authorises. */
export function userTypeOf(accessToken: string): 'platform' | 'tenant' {
  try {
    const payload = JSON.parse(Buffer.from(accessToken.split('.')[1] ?? '', 'base64url').toString('utf8'));
    return payload.utype === 'platform' ? 'platform' : 'tenant';
  } catch {
    return 'tenant';
  }
}

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
export const isUuid = (value: string | undefined | null): value is string => !!value && UUID.test(value);

/** Rejects cross-site calls to the session handlers (defence in depth on top of SameSite=Strict). */
export function isSameOrigin(request: NextRequest): boolean {
  const origin = request.headers.get('origin');
  return !origin || origin === request.nextUrl.origin;
}

const json = (body: object, status = 200) => NextResponse.json(body, { status });
const fail = (message: string, status: number, extra: object = {}) => json({ isSuccess: false, data: null, message, ...extra }, status);

export interface SessionConfig {
  /** Cookie name prefix: `wk` (tenant portal) or `wka` (admin panel). */
  cookiePrefix: string;
  /** The only account type this app accepts. */
  userType: 'platform' | 'tenant';
  /** Tenant portal only: Workora staff may open an organization here in support mode (FR-AC.5). */
  allowSupport?: boolean;
  /** Shown when an account of the other type signs in here. */
  wrongAppMessage: string;
}

export function sessionCookieNames(prefix: string) {
  return { session: `${prefix}_session`, company: `${prefix}_company`, support: `${prefix}_support` };
}

export function createSessionHandlers(config: SessionConfig) {
  const names = sessionCookieNames(config.cookiePrefix);
  const base = () => ({
    path: '/',
    secure: process.env.NODE_ENV === 'production',
    sameSite: 'strict' as const,
    httpOnly: true,
    domain: process.env.SESSION_COOKIE_DOMAIN || undefined,
  });
  const setSession = (res: NextResponse, refreshToken: string, maxAge = REFRESH_MAX_AGE) => res.cookies.set(names.session, refreshToken, { ...base(), maxAge });
  const setSupport = (res: NextResponse, support: SupportSession | null) =>
    res.cookies.set(names.support, support ? encodeSupport(support) : '', { ...base(), maxAge: support ? SUPPORT_MAX_AGE : 0 });
  const supportOf = (request: NextRequest) => (config.allowSupport ? decodeSupport(request.cookies.get(names.support)?.value) : null);
  const setCompany = (res: NextResponse, companyUuid: string | null) =>
    res.cookies.set(names.company, companyUuid ?? '', { ...base(), maxAge: companyUuid ? REFRESH_MAX_AGE : 0 });
  const clear = (res: NextResponse) => {
    res.cookies.set(names.session, '', { ...base(), maxAge: 0 });
    setCompany(res, null);
    setSupport(res, null);
    return res;
  };

  /**
   * Refresh token to the cookie, access token to the body; refuses accounts that belong to the other app.
   * With `support`, the account is Workora staff working in an organization: the session cookie lives as long as the
   * support cookie, and the body tells the page which organization is open.
   */
  async function tokenResponse(result: BackendResult<TokenPair>, support: SupportSession | null = null): Promise<NextResponse> {
    const tokens = result.body?.data;
    if (!result.body?.isSuccess || !tokens) {
      return fail(result.body?.message ?? 'Sign-in failed.', result.status >= 400 ? result.status : 400, {
        errorCode: result.body?.errorCode ?? null,
        errors: result.body?.errors ?? null,
      });
    }
    if (userTypeOf(tokens.accessToken) !== (support ? 'platform' : config.userType)) {
      // End the session we just got so the refresh token can't be used anywhere.
      await fetch(`${apiBase()}/api/v1/auth/logout`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${tokens.accessToken}` },
        body: JSON.stringify({ refreshToken: tokens.refreshToken }),
        cache: 'no-store',
      }).catch(() => undefined);
      return clear(fail(config.wrongAppMessage, 403, { errorCode: 'WRONG_APP' }));
    }
    const res = json({ isSuccess: true, data: { accessToken: tokens.accessToken, expiresIn: tokens.expiresIn, ...(support ? { support } : {}) } });
    if (support) {
      setSession(res, tokens.refreshToken, SUPPORT_MAX_AGE);
      setSupport(res, support);
    } else {
      setSession(res, tokens.refreshToken);
    }
    return res;
  }

  const forbidden = () => fail('Cross-site request refused.', 403);

  return {
    cookieNames: names,

    async login(request: NextRequest) {
      if (!isSameOrigin(request)) return forbidden();
      const { email, password } = (await request.json().catch(() => ({}))) as { email?: string; password?: string };
      const res = await tokenResponse(await backend<TokenPair>('/api/v1/auth/login', { email, password }, request));
      // A new sign-in starts in the user's default company, outside any support session.
      if (res.ok) {
        setCompany(res, null);
        setSupport(res, null);
      }
      return res;
    },
    /** Portal only: starts a support session from the admin app's one-time code (FR-AC.5). */
    async startSupport(request: NextRequest) {
      if (!isSameOrigin(request)) return forbidden();
      if (!config.allowSupport) return fail('Not found.', 404);
      const { code } = (await request.json().catch(() => ({}))) as { code?: string };
      if (!code || typeof code !== 'string') return fail('The support code is missing.', 400);
      const result = await backend<SupportStart>('/api/v1/auth/support-session', { code }, request);
      const data = result.body?.data;
      if (!result.body?.isSuccess || !data) return fail(result.body?.message ?? 'Support sign-in failed.', result.status >= 400 ? result.status : 400);
      const support: SupportSession = {
        tenantUuid: data.tenantUuid, tenantName: data.tenantName, reason: data.reason, allowChanges: data.allowChanges, companyUuid: data.companyUuid,
      };
      const res = await tokenResponse({ status: result.status, body: { isSuccess: true, data } }, support);
      if (res.ok) setCompany(res, null);
      return res;
    },

    async refresh(request: NextRequest) {
      if (!isSameOrigin(request)) return forbidden();
      const refreshToken = request.cookies.get(names.session)?.value;
      if (!refreshToken) return clear(fail('No session.', 401));
      const support = supportOf(request);
      // Without the company the backend would fall back to the user's default company after a switch.
      // In support mode the company travels as a header instead, so the token has none.
      const company = request.cookies.get(names.company)?.value;
      const res = await tokenResponse(
        await backend<TokenPair>('/api/v1/auth/refresh-token', { refreshToken, companyUuid: !support && isUuid(company) ? company : null }, request, false),
        support,
      );
      // A refused refresh token is dead: drop it so the middleware sends the user to the login page.
      return res.ok ? res : clear(fail('Your session has expired.', 401));
    },

    async switchCompany(request: NextRequest) {
      if (!isSameOrigin(request)) return forbidden();
      const refreshToken = request.cookies.get(names.session)?.value;
      const { companyUuid } = (await request.json().catch(() => ({}))) as { companyUuid?: string };
      if (!refreshToken || !isUuid(companyUuid)) return fail('No session or company.', 400);
      const support = supportOf(request);
      if (support) {
        // Support mode: the company is a header the API checks against the organization; keep it in the support cookie.
        const res = await tokenResponse(await backend<TokenPair>('/api/v1/auth/refresh-token', { refreshToken, companyUuid: null }, request, false), { ...support, companyUuid });
        return res.ok ? res : clear(fail('Your session has expired.', 401));
      }
      const res = await tokenResponse(await backend<TokenPair>('/api/v1/auth/switch-company', { refreshToken, companyUuid }, request));
      if (res.ok) setCompany(res, companyUuid);
      return res;
    },

    async logout(request: NextRequest) {
      if (!isSameOrigin(request)) return forbidden();
      const refreshToken = request.cookies.get(names.session)?.value;
      if (refreshToken && request.headers.get('authorization')) await backend('/api/v1/auth/logout', { refreshToken }, request);
      return clear(json({ isSuccess: true, data: true }));
    },
  };
}
