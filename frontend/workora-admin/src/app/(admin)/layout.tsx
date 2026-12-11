'use client';

import type { ReactNode } from 'react';
import { RequireSession } from '@workora/shared/components/access/require-session';
import { AppShell } from '@workora/shared/components/layout/app-shell';
import { adminNavigation } from '@/constants/navigation';

export default function AdminLayout({ children }: { children: ReactNode }) {
  return (
    <RequireSession userType="platform" wrongAppMessage="This account belongs to an organization. Sign in to the Workora portal instead.">
      <AppShell navigation={adminNavigation} homeLabel="Workora Admin" sessionsHref="/sessions">{children}</AppShell>
    </RequireSession>
  );
}
