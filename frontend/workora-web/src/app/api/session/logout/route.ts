import { NextResponse, type NextRequest } from 'next/server';
import { backend, clearSessionCookies, forbidden, isSameOrigin, SESSION_COOKIE } from '@/lib/server/session';

export async function POST(request: NextRequest) {
  if (!isSameOrigin(request)) return forbidden();
  const refreshToken = request.cookies.get(SESSION_COOKIE)?.value;
  if (refreshToken && request.headers.get('authorization')) {
    await backend('/api/v1/auth/logout', { refreshToken }, request);
  }
  const response = NextResponse.json({ isSuccess: true, data: true });
  clearSessionCookies(response);
  return response;
}
