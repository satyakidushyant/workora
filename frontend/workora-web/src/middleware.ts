import { NextResponse, type NextRequest } from 'next/server';

const AUTH_PAGES = ['/login', '/forgot-password', '/reset-password', '/set-password'];

/**
 * Edge routing only: presence and area of the session (Comprehensive Docs §4.1). No permission checks here;
 * layout guards and the API decide access.
 */
export function middleware(request: NextRequest) {
  const session = request.cookies.get('wk_session')?.value;
  const area = request.cookies.get('wk_area')?.value === 'platform' ? 'platform' : 'tenant';
  const { pathname, search } = request.nextUrl;
  const isAuthPage = AUTH_PAGES.some((p) => pathname === p || pathname.startsWith(`${p}/`));
  const home = area === 'platform' ? '/platform/dashboard' : '/app/dashboard';

  if (!session) {
    if (isAuthPage) return NextResponse.next();
    const target = pathname === '/' ? '/login' : `/login?redirect=${encodeURIComponent(pathname + search)}`;
    return NextResponse.redirect(new URL(target, request.url));
  }

  if (pathname === '/' || pathname === '/login') return NextResponse.redirect(new URL(home, request.url));
  if (pathname.startsWith('/platform') && area !== 'platform') return NextResponse.redirect(new URL('/app/dashboard', request.url));
  return NextResponse.next();
}

export const config = { matcher: ['/((?!_next|favicon.ico|images|api/).*)'] };
