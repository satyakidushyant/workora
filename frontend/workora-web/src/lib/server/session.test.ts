import { describe, expect, it, vi } from 'vitest';

vi.mock('server-only', () => ({}));
const { areaOf, tokenResponse } = await import('./session');

const jwt = (payload: object) => `h.${Buffer.from(JSON.stringify(payload)).toString('base64url')}.s`;

describe('session route helpers', () => {
  it('reads the area from the utype claim', () => {
    expect(areaOf(jwt({ utype: 'platform' }))).toBe('platform');
    expect(areaOf(jwt({ utype: 'tenant' }))).toBe('tenant');
    expect(areaOf('garbage')).toBe('tenant');
  });

  it('puts the refresh token in an httpOnly cookie and never in the body', async () => {
    const access = jwt({ utype: 'tenant' });
    const res = tokenResponse({ status: 200, body: { isSuccess: true, data: { accessToken: access, refreshToken: 'refresh-secret', expiresIn: 900 } } });
    const body = await res.json();
    expect(body.data).toEqual({ accessToken: access, expiresIn: 900, area: 'tenant' });
    expect(JSON.stringify(body)).not.toContain('refresh-secret');
    const cookie = res.cookies.get('wk_session');
    expect(cookie?.value).toBe('refresh-secret');
    expect(cookie?.httpOnly).toBe(true);
    expect(cookie?.sameSite).toBe('strict');
    expect(res.cookies.get('wk_area')?.value).toBe('tenant');
  });

  it('passes failures through without cookies', async () => {
    const res = tokenResponse({ status: 401, body: { isSuccess: false, data: null, message: 'Invalid email or password.' } });
    expect(res.status).toBe(401);
    expect((await res.json()).message).toBe('Invalid email or password.');
    expect(res.cookies.get('wk_session')).toBeUndefined();
  });
});

describe('company cookie', () => {
  it('accepts only uuids', async () => {
    const { isUuid } = await import('./session');
    expect(isUuid('4b3dc240-2f7f-4788-8f5c-1805306d17f3')).toBe(true);
    expect(isUuid('x; Path=/')).toBe(false);
    expect(isUuid(undefined)).toBe(false);
  });
});
