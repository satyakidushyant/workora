import 'server-only';
import { NextResponse, type NextRequest } from 'next/server';

/** Server-side helpers for the session route handlers (BFF, Comprehensive Docs §5.1). */
export const SESSION_COOKIE = 'wk_session';
export const AREA_COOKIE = 'wk_area';
/** Company chosen with switch-company; sent on every refresh so the session stays in that company. */
export const COMPANY_COOKIE = 'wk_company';
const REFRESH_MAX_AGE = 60 * 60 * 24 * 7;

const apiBase = () => (process.env.API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_BASE_URL ?? 'http://localhost:5199').replace(/\/$/, '');

interface BackendResult<T> {
  status: number;
  body: { isSuccess: boolean; data: T | null; message?: string | null; errorCode?: string | null; errors?: unknown } | null;
}

/** Calls the backend from the server. Never forwards cookies; only the bearer token when given. */
export async function backend<T>(path: string, body: unknown, request?: NextRequest): Promise<BackendResult<T>> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' };
  const auth = request?.headers.get('authorization');
  if (auth) headers.Authorization = auth;
  const forwardedFor = request?.headers.get('x-forwarded-for');
  if (forwardedFor) headers['X-Forwarded-For'] = forwardedFor;

  try {
    const res = await fetch(`${apiBase()}${path}`, { method: 'POST', headers, body: JSON.stringify(body), cache: 'no-store' });
    const text = await res.text();
    return { status: res.status, body: text ? JSON.parse(text) : null };
  } catch {
    return { status: 503, body: { isSuccess: false, data: null, message: 'The Workora API is not reachable.' } };
  }
}

/** Reads `utype` from the access token: only used to route between /platform and /app, never to authorise. */
export function areaOf(accessToken: string): 'platform' | 'tenant' {
  try {
    const payload = JSON.parse(Buffer.from(accessToken.split('.')[1] ?? '', 'base64url').toString('utf8'));
    return payload.utype === 'platform' ? 'platform' : 'tenant';
  } catch {
    return 'tenant';
  }
}

function cookieBase() {
  return {
    path: '/',
    secure: process.env.NODE_ENV === 'production',
    sameSite: 'strict' as const,
    domain: process.env.SESSION_COOKIE_DOMAIN || undefined,
  };
}

export function setSessionCookies(response: NextResponse, refreshToken: string, area: 'platform' | 'tenant') {
  response.cookies.set(SESSION_COOKIE, refreshToken, { ...cookieBase(), httpOnly: true, maxAge: REFRESH_MAX_AGE });
  response.cookies.set(AREA_COOKIE, area, { ...cookieBase(), httpOnly: false, maxAge: REFRESH_MAX_AGE });
}

export function setCompanyCookie(response: NextResponse, companyUuid: string | null) {
  response.cookies.set(COMPANY_COOKIE, companyUuid ?? '', { ...cookieBase(), httpOnly: true, maxAge: companyUuid ? REFRESH_MAX_AGE : 0 });
}

export function clearSessionCookies(response: NextResponse) {
  response.cookies.set(SESSION_COOKIE, '', { ...cookieBase(), httpOnly: true, maxAge: 0 });
  response.cookies.set(AREA_COOKIE, '', { ...cookieBase(), httpOnly: false, maxAge: 0 });
  setCompanyCookie(response, null);
}

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
export const isUuid = (value: string | undefined | null): value is string => !!value && UUID.test(value);

export interface TokenPair {
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
}

/** Turns a backend token response into the browser response: refresh token to the cookie, access token to the body. */
export function tokenResponse(result: BackendResult<TokenPair>): NextResponse {
  const tokens = result.body?.data;
  if (!result.body?.isSuccess || !tokens) {
    const failed = NextResponse.json(
      { isSuccess: false, data: null, message: result.body?.message ?? 'Sign-in failed.', errorCode: result.body?.errorCode ?? null, errors: result.body?.errors ?? null },
      { status: result.status >= 400 ? result.status : 400 },
    );
    return failed;
  }

  const area = areaOf(tokens.accessToken);
  const response = NextResponse.json({ isSuccess: true, data: { accessToken: tokens.accessToken, expiresIn: tokens.expiresIn, area } });
  setSessionCookies(response, tokens.refreshToken, area);
  return response;
}

/** Rejects cross-site calls to the session handlers (defence in depth on top of SameSite=Strict). */
export function isSameOrigin(request: NextRequest): boolean {
  const origin = request.headers.get('origin');
  return !origin || origin === request.nextUrl.origin;
}

export const forbidden = () => NextResponse.json({ isSuccess: false, data: null, message: 'Cross-site request refused.' }, { status: 403 });
