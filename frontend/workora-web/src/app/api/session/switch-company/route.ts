import { NextResponse, type NextRequest } from 'next/server';
import { backend, forbidden, isSameOrigin, isUuid, SESSION_COOKIE, setCompanyCookie, tokenResponse, type TokenPair } from '@/lib/server/session';

export async function POST(request: NextRequest) {
  if (!isSameOrigin(request)) return forbidden();
  const refreshToken = request.cookies.get(SESSION_COOKIE)?.value;
  const { companyUuid } = (await request.json().catch(() => ({}))) as { companyUuid?: string };
  if (!refreshToken || !isUuid(companyUuid)) {
    return NextResponse.json({ isSuccess: false, data: null, message: 'No session or company.' }, { status: 400 });
  }
  const response = tokenResponse(await backend<TokenPair>('/api/v1/auth/switch-company', { refreshToken, companyUuid }, request));
  if (response.ok) setCompanyCookie(response, companyUuid);
  return response;
}
