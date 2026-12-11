import { afterEach, describe, expect, it, vi } from 'vitest';
import { NextRequest } from 'next/server';

vi.mock('server-only', () => ({}));
const { createSessionHandlers, decodeSupport, isUuid, userTypeOf } = await import('./session');

const jwt = (payload: object) => `h.${Buffer.from(JSON.stringify(payload)).toString('base64url')}.s`;
const ok = (accessToken: string) =>
  new Response(JSON.stringify({ isSuccess: true, data: { accessToken, refreshToken: 'refresh-secret', expiresIn: 900 } }), { status: 200 });
const login = (url = 'http://localhost:3000/api/session/login') =>
  new NextRequest(url, { method: 'POST', body: JSON.stringify({ email: 'a@b.test', password: 'x' }) });

const tenant = createSessionHandlers({ cookiePrefix: 'wk', userType: 'tenant', wrongAppMessage: 'Use the admin panel.' });
const admin = createSessionHandlers({ cookiePrefix: 'wka', userType: 'platform', wrongAppMessage: 'Use the tenant portal.' });
const portal = createSessionHandlers({ cookiePrefix: 'wk', userType: 'tenant', wrongAppMessage: 'Use the admin panel.', allowSupport: true });
const TENANT = '4b3dc240-2f7f-4788-8f5c-1805306d17f3';
const COMPANY = '9a3dc240-2f7f-4788-8f5c-1805306d17f4';
const supportCookie = (s: object) => Buffer.from(JSON.stringify(s)).toString('base64url');
const started = (accessToken: string) => new Response(JSON.stringify({
  isSuccess: true,
  data: { accessToken, refreshToken: 'support-refresh', expiresIn: 900, tenantUuid: TENANT, tenantName: 'Globex', companyUuid: COMPANY, reason: 'Ticket 42', allowChanges: false },
}), { status: 200 });
const post = (url: string, body: object, cookies: Record<string, string> = {}) => {
  const r = new NextRequest(url, { method: 'POST', body: JSON.stringify(body) });
  for (const [k, v] of Object.entries(cookies)) r.cookies.set(k, v);
  return r;
};

afterEach(() => vi.unstubAllGlobals());

describe('session handlers', () => {
  it('reads the user type from the utype claim', () => {
    expect(userTypeOf(jwt({ utype: 'platform' }))).toBe('platform');
    expect(userTypeOf(jwt({ utype: 'tenant' }))).toBe('tenant');
    expect(userTypeOf('garbage')).toBe('tenant');
  });

  it('puts the refresh token in an httpOnly cookie named for the app and never in the body', async () => {
    const access = jwt({ utype: 'tenant' });
    vi.stubGlobal('fetch', vi.fn(async () => ok(access)));
    const res = await tenant.login(login());
    const body = await res.json();
    expect(body.data).toEqual({ accessToken: access, expiresIn: 900 });
    expect(JSON.stringify(body)).not.toContain('refresh-secret');
    const cookie = res.cookies.get('wk_session');
    expect(cookie?.value).toBe('refresh-secret');
    expect(cookie?.httpOnly).toBe(true);
    expect(cookie?.sameSite).toBe('strict');
  });

  it('refuses an account of the other type and revokes its token', async () => {
    const fetchMock = vi.fn<(url: string, init?: RequestInit) => Promise<Response>>(async () => ok(jwt({ utype: 'tenant' })));
    vi.stubGlobal('fetch', fetchMock);
    const res = await admin.login(login('http://localhost:3001/api/session/login'));
    expect(res.status).toBe(403);
    expect((await res.json()).message).toBe('Use the tenant portal.');
    expect(res.cookies.get('wka_session')?.value).toBe('');
    expect(String(fetchMock.mock.calls[1]![0])).toContain('/api/v1/auth/logout');
  });

  it('passes failures through without a session cookie', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(JSON.stringify({ isSuccess: false, data: null, message: 'Invalid email or password.' }), { status: 401 })));
    const res = await tenant.login(login());
    expect(res.status).toBe(401);
    expect((await res.json()).message).toBe('Invalid email or password.');
    expect(res.cookies.get('wk_session')).toBeUndefined();
  });

  it('refuses cross-site calls', async () => {
    const req = new NextRequest('http://localhost:3000/api/session/login', { method: 'POST', headers: { origin: 'https://evil.test' }, body: '{}' });
    expect((await tenant.login(req)).status).toBe(403);
  });

  it('starts a support session in the portal from a one-time code, with a short-lived staff session', async () => {
    const access = jwt({ utype: 'platform' });
    const fetchMock = vi.fn<(url: string, init?: RequestInit) => Promise<Response>>(async () => started(access));
    vi.stubGlobal('fetch', fetchMock);
    const res = await portal.startSupport(post('http://localhost:3002/api/session/support', { code: 'abc' }));
    const body = await res.json();
    expect(String(fetchMock.mock.calls[0]![0])).toContain('/api/v1/auth/support-session');
    expect(body.data.accessToken).toBe(access);
    expect(body.data.support).toEqual({ tenantUuid: TENANT, tenantName: 'Globex', reason: 'Ticket 42', allowChanges: false, companyUuid: COMPANY });
    expect(JSON.stringify(body)).not.toContain('support-refresh');
    expect(res.cookies.get('wk_session')?.value).toBe('support-refresh');
    expect(res.cookies.get('wk_session')?.maxAge).toBe(8 * 60 * 60);
    expect(decodeSupport(res.cookies.get('wk_support')?.value)?.tenantUuid).toBe(TENANT);
    expect(res.cookies.get('wk_support')?.httpOnly).toBe(true);
  });

  it('refuses support sessions in the admin panel and without a code', async () => {
    expect((await admin.startSupport(post('http://localhost:3001/api/session/support', { code: 'abc' }))).status).toBe(404);
    expect((await portal.startSupport(post('http://localhost:3002/api/session/support', {}))).status).toBe(400);
  });

  it('sends the browser user agent and address to the backend, and no bearer on refresh (FR-03.6)', async () => {
    const fetchMock = vi.fn<(url: string, init?: RequestInit) => Promise<Response>>(async () => ok(jwt({ utype: 'tenant' })));
    vi.stubGlobal('fetch', fetchMock);
    const r = new NextRequest('http://localhost:3000/api/session/login', { method: 'POST', body: JSON.stringify({ email: 'a@b.test', password: 'x' }),
      headers: { 'user-agent': 'Mozilla/5.0 (Windows NT 10.0) Chrome/131', 'x-forwarded-for': '6.6.6.6, 203.0.113.9' } });
    await tenant.login(r);
    const sent = fetchMock.mock.calls[0]![1]!.headers as Record<string, string>;
    expect(sent['X-Client-User-Agent']).toContain('Chrome/131');
    expect(sent['X-Forwarded-For']).toBe('203.0.113.9');
    const refresh = post('http://localhost:3000/api/session/refresh', {}, { wk_session: 'r' });
    refresh.headers.set('authorization', 'Bearer stale');
    refresh.headers.set('user-agent', 'Firefox/133');
    await tenant.refresh(refresh);
    const again = fetchMock.mock.calls[1]![1]!.headers as Record<string, string>;
    expect(again.Authorization).toBeUndefined();
    expect(again['X-Client-User-Agent']).toBe('Firefox/133');
  });

  it('keeps a support session across refreshes and sends no company to the backend', async () => {
    const access = jwt({ utype: 'platform' });
    const fetchMock = vi.fn<(url: string, init?: RequestInit) => Promise<Response>>(async () => ok(access));
    vi.stubGlobal('fetch', fetchMock);
    const support = { tenantUuid: TENANT, tenantName: 'Globex', reason: 'Ticket 42', allowChanges: true, companyUuid: COMPANY };
    const res = await portal.refresh(post('http://localhost:3002/api/session/refresh', {}, { wk_session: 'r', wk_support: supportCookie(support), wk_company: COMPANY }));
    expect((await res.json()).data.support).toEqual(support);
    expect(JSON.parse(String(fetchMock.mock.calls[0]![1]!.body)).companyUuid).toBeNull();
  });

  it('switches company inside a support session by updating the support cookie', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => ok(jwt({ utype: 'platform' }))));
    const support = { tenantUuid: TENANT, tenantName: 'Globex', reason: 'Ticket 42', allowChanges: false, companyUuid: null };
    const res = await portal.switchCompany(post('http://localhost:3002/api/session/switch-company', { companyUuid: COMPANY }, { wk_session: 'r', wk_support: supportCookie(support) }));
    expect((await res.json()).data.support.companyUuid).toBe(COMPANY);
    expect(decodeSupport(res.cookies.get('wk_support')?.value)?.companyUuid).toBe(COMPANY);
  });

  it('ignores a staff token without a support cookie in the portal', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => ok(jwt({ utype: 'platform' }))));
    const res = await portal.refresh(post('http://localhost:3002/api/session/refresh', {}, { wk_session: 'r' }));
    expect(res.status).toBe(401);
  });

  it('drops the support cookie on sign-out and rejects a forged one', async () => {
    const res = await portal.logout(post('http://localhost:3002/api/session/logout', {}, { wk_support: 'x' }));
    expect(res.cookies.get('wk_support')?.value).toBe('');
    expect(decodeSupport(supportCookie({ tenantUuid: 'x; Path=/', reason: 'r', companyUuid: null }))).toBeNull();
    expect(decodeSupport(supportCookie({ tenantUuid: TENANT, reason: '', companyUuid: null }))).toBeNull();
    expect(decodeSupport('garbage')).toBeNull();
  });

  it('accepts only uuids for the company cookie', () => {
    expect(isUuid('4b3dc240-2f7f-4788-8f5c-1805306d17f3')).toBe(true);
    expect(isUuid('x; Path=/')).toBe(false);
    expect(isUuid(undefined)).toBe(false);
  });
});
