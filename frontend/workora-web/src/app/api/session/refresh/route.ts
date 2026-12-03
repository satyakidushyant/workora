import { NextResponse, type NextRequest } from 'next/server';
import { backend, clearSessionCookies, COMPANY_COOKIE, forbidden, isSameOrigin, isUuid, SESSION_COOKIE, tokenResponse, type TokenPair } from '@/lib/server/session';

export async function POST(request: NextRequest) {
  if (!isSameOrigin(request)) return forbidden();
  const refreshToken = request.cookies.get(SESSION_COOKIE)?.value;
  if (!refreshToken) {
    const response = NextResponse.json({ isSuccess: false, data: null, message: 'No session.' }, { status: 401 });
    clearSessionCookies(response);
    return response;
  }

  // Without the company the backend would fall back to the user's default company after a switch.
  const company = request.cookies.get(COMPANY_COOKIE)?.value;
  const companyUuid = isUuid(company) ? company : null;
  const response = tokenResponse(await backend<TokenPair>('/api/v1/auth/refresh-token', { refreshToken, companyUuid }));
  if (response.status >= 400) {
    // A refused refresh token is dead: drop it so the middleware sends the user to the login page.
    const expired = NextResponse.json({ isSuccess: false, data: null, message: 'Your session has expired.' }, { status: 401 });
    clearSessionCookies(expired);
    return expired;
  }
  return response;
}
