import type { NextRequest } from 'next/server';
import { routeBySession } from '@workora/shared/lib/server/middleware';

export function middleware(request: NextRequest) {
  return routeBySession(request, 'wka_session', '/dashboard');
}

export const config = { matcher: ['/((?!_next|favicon.ico|icon.svg|images|api/).*)'] };
