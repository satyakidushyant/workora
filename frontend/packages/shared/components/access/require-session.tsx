'use client';

import { usePathname, useRouter } from 'next/navigation';
import { useEffect, type ReactNode } from 'react';
import { FullPageSpinner } from '../ui/feedback';
import { api, sessionCall, signOut } from '../../lib/axios';
import { bootstrapSession } from '../../services/session';
import { useSessionStore } from '../../store/session.store';
import type { UserType } from '../../types/me';

/**
 * Layout guard: restores the session, then checks that the account belongs to this app
 * (platform staff → admin panel, organization users → tenant portal).
 */
export function RequireSession({ userType, wrongAppMessage, children }: { userType: UserType; wrongAppMessage: string; children: ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const { status, me } = useSessionStore();

  useEffect(() => {
    bootstrapSession().catch(async () => {
      // Drop the cookies first, otherwise the middleware would send the user straight back here.
      await api.post('/api/session/logout', undefined, sessionCall).catch(() => undefined);
      router.replace(`/login?redirect=${encodeURIComponent(pathname)}`);
    });
  }, [router, pathname]);

  // Workora staff in a support session work inside the portal as the organization (FR-AC.5).
  const wrongApp = !!me && me.userType !== userType && !(userType === 'tenant' && me.supportMode);
  useEffect(() => {
    if (wrongApp) void signOut(wrongAppMessage);
  }, [wrongApp, wrongAppMessage]);

  if (status !== 'ready' || !me || wrongApp) return <FullPageSpinner />;
  return <>{children}</>;
}
