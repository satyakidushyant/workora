'use client';

import { usePathname, useRouter } from 'next/navigation';
import { useEffect, type ReactNode } from 'react';
import { FullPageSpinner } from '@/components/ui/feedback';
import { api, sessionCall } from '@/lib/axios';
import { bootstrapSession } from '@/services/session';
import { useSessionStore } from '@/store/session.store';
import { useSupportModeStore } from '@/store/support-mode.store';

/**
 * Layout guard for /platform and /app: restores the session, then checks the area.
 * A platform user may use /app only in support mode.
 */
export function RequireSession({ area, children }: { area: 'platform' | 'tenant'; children: ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const { status, me } = useSessionStore();
  const supportActive = useSupportModeStore((s) => s.active);

  useEffect(() => {
    bootstrapSession().catch(async () => {
      // Drop the cookies first, otherwise the middleware would send the user straight back here.
      await api.post('/api/session/logout', undefined, sessionCall).catch(() => undefined);
      router.replace(`/login?redirect=${encodeURIComponent(pathname)}`);
    });
  }, [router, pathname]);

  const wrongArea =
    !!me && ((area === 'platform' && me.userType !== 'platform') || (area === 'tenant' && me.userType === 'platform' && !supportActive));

  useEffect(() => {
    if (!wrongArea) return;
    router.replace(area === 'platform' ? '/app/dashboard' : '/platform/organizations');
  }, [wrongArea, area, router]);

  if (status !== 'ready' || !me || wrongArea) return <FullPageSpinner />;
  return <>{children}</>;
}
