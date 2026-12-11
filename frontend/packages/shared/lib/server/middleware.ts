import { NextResponse, type NextRequest } from 'next/server';

const AUTH_PAGES = ['/login', '/forgot-password', '/reset-password', '/set-password'];
/** Pages anyone may open, signed in or not (a candidate's offer link, the start of a support session, a gate's QR screen). */
const PUBLIC_PAGES = ['/offer', '/support', '/qr-display'];

/**
 * Edge routing for both apps (Comprehensive Docs §4.1): no session → login page; signed in → away from login.
 * No permission checks here; layout guards and the API decide access.
 */
export function routeBySession(request: NextRequest, sessionCookie: string, home: string) {
  const session = request.cookies.get(sessionCookie)?.value;
  const { pathname, search } = request.nextUrl;
  const isAuthPage = AUTH_PAGES.some((p) => pathname === p || pathname.startsWith(`${p}/`));
  if (PUBLIC_PAGES.some((p) => pathname === p || pathname.startsWith(`${p}/`))) return NextResponse.next();

  if (!session) {
    if (isAuthPage) return NextResponse.next();
    const target = pathname === '/' ? '/login' : `/login?redirect=${encodeURIComponent(pathname + search)}`;
    return NextResponse.redirect(new URL(target, request.url));
  }
  if (pathname === '/' || pathname === '/login') return NextResponse.redirect(new URL(home, request.url));
  return NextResponse.next();
}

export const middlewareMatcher = ['/((?!_next|favicon.ico|images|api/).*)'];
