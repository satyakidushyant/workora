import type { NextRequest } from 'next/server';
import { backend, forbidden, isSameOrigin, setCompanyCookie, tokenResponse, type TokenPair } from '@/lib/server/session';

export async function POST(request: NextRequest) {
  if (!isSameOrigin(request)) return forbidden();
  const { email, password } = (await request.json().catch(() => ({}))) as { email?: string; password?: string };
  const response = tokenResponse(await backend<TokenPair>('/api/v1/auth/login', { email, password }, request));
  // A new sign-in starts in the user's default company.
  if (response.ok) setCompanyCookie(response, null);
  return response;
}
