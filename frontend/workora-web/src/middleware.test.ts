import { NextRequest } from 'next/server';
import { describe, expect, it } from 'vitest';
import { middleware } from './middleware';

const req = (path: string, cookies: Record<string, string> = {}) => {
  const r = new NextRequest(new URL(path, 'http://localhost:3000'));
  for (const [k, v] of Object.entries(cookies)) r.cookies.set(k, v);
  return r;
};
const location = (res: Response) => res.headers.get('location');

describe('middleware', () => {
  it('sends visitors without a session to the login page with a redirect', () => {
    expect(location(middleware(req('/app/employees?x=1')))).toBe('http://localhost:3000/login?redirect=%2Fapp%2Femployees%3Fx%3D1');
    expect(location(middleware(req('/')))).toBe('http://localhost:3000/login');
  });

  it('lets visitors see the auth pages', () => {
    expect(location(middleware(req('/login')))).toBeNull();
    expect(location(middleware(req('/reset-password?token=a')))).toBeNull();
  });

  it('sends signed-in users home by area', () => {
    expect(location(middleware(req('/login', { wk_session: 'r', wk_area: 'platform' })))).toBe('http://localhost:3000/platform/dashboard');
    expect(location(middleware(req('/', { wk_session: 'r', wk_area: 'tenant' })))).toBe('http://localhost:3000/app/dashboard');
  });

  it('keeps tenant users out of the platform console', () => {
    expect(location(middleware(req('/platform/organizations', { wk_session: 'r', wk_area: 'tenant' })))).toBe('http://localhost:3000/app/dashboard');
    expect(location(middleware(req('/app/dashboard', { wk_session: 'r', wk_area: 'platform' })))).toBeNull();
  });
});
