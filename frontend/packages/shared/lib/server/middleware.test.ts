import { NextRequest } from 'next/server';
import { describe, expect, it } from 'vitest';
import { routeBySession } from './middleware';

const req = (path: string, cookies: Record<string, string> = {}) => {
  const r = new NextRequest(new URL(path, 'http://localhost:3000'));
  for (const [k, v] of Object.entries(cookies)) r.cookies.set(k, v);
  return r;
};
const route = (r: NextRequest) => routeBySession(r, 'wk_session', '/app/dashboard').headers.get('location');

describe('routeBySession', () => {
  it('sends visitors without a session to the login page with a redirect', () => {
    expect(route(req('/app/employees?x=1'))).toBe('http://localhost:3000/login?redirect=%2Fapp%2Femployees%3Fx%3D1');
    expect(route(req('/'))).toBe('http://localhost:3000/login');
  });

  it('lets anyone open the start of a support session', () => {
    expect(route(req('/support'))).toBeNull();
    expect(route(req('/support', { wk_session: 'r' }))).toBeNull();
  });

  it('lets visitors see the auth pages', () => {
    expect(route(req('/login'))).toBeNull();
    expect(route(req('/reset-password?token=a'))).toBeNull();
  });

  it('sends signed-in users home', () => {
    expect(route(req('/login', { wk_session: 'r' }))).toBe('http://localhost:3000/app/dashboard');
    expect(route(req('/', { wk_session: 'r' }))).toBe('http://localhost:3000/app/dashboard');
    expect(route(req('/app/users', { wk_session: 'r' }))).toBeNull();
  });

  it('ignores the other app\'s session cookie', () => {
    expect(route(req('/app/dashboard', { wka_session: 'r' }))).toBe('http://localhost:3000/login?redirect=%2Fapp%2Fdashboard');
  });
});
