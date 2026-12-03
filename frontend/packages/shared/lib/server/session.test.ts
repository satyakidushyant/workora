import { afterEach, describe, expect, it, vi } from 'vitest';
import { NextRequest } from 'next/server';

vi.mock('server-only', () => ({}));
const { createSessionHandlers, isUuid, userTypeOf } = await import('./session');

const jwt = (payload: object) => `h.${Buffer.from(JSON.stringify(payload)).toString('base64url')}.s`;
const ok = (accessToken: string) =>
  new Response(JSON.stringify({ isSuccess: true, data: { accessToken, refreshToken: 'refresh-secret', expiresIn: 900 } }), { status: 200 });
const login = (url = 'http://localhost:3000/api/session/login') =>
  new NextRequest(url, { method: 'POST', body: JSON.stringify({ email: 'a@b.test', password: 'x' }) });

const tenant = createSessionHandlers({ cookiePrefix: 'wk', userType: 'tenant', wrongAppMessage: 'Use the admin panel.' });
const admin = createSessionHandlers({ cookiePrefix: 'wka', userType: 'platform', wrongAppMessage: 'Use the tenant portal.' });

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

  it('accepts only uuids for the company cookie', () => {
    expect(isUuid('4b3dc240-2f7f-4788-8f5c-1805306d17f3')).toBe(true);
    expect(isUuid('x; Path=/')).toBe(false);
    expect(isUuid(undefined)).toBe(false);
  });
});
