'use client';

import type { ReactNode } from 'react';
import { RequireSession } from '@/components/access/require-session';
import { AppShell } from '@/components/layout/app-shell';
import { tenantNavigation } from '@/constants/navigation';
import { useSessionStore } from '@/store/session.store';

function TenantShell({ children }: { children: ReactNode }) {
  const tenantName = useSessionStore((s) => s.me?.tenant?.name ?? 'Organization');
  return <AppShell navigation={tenantNavigation} homeLabel={tenantName} showCompanySwitcher>{children}</AppShell>;
}

export default function TenantLayout({ children }: { children: ReactNode }) {
  return (
    <RequireSession area="tenant">
      <TenantShell>{children}</TenantShell>
    </RequireSession>
  );
}
