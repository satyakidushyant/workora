'use client';

import type { ReactNode } from 'react';
import { RequireSession } from '@/components/access/require-session';
import { AppShell } from '@/components/layout/app-shell';
import { platformNavigation } from '@/constants/navigation';

export default function PlatformLayout({ children }: { children: ReactNode }) {
  return (
    <RequireSession area="platform">
      <AppShell navigation={platformNavigation} homeLabel="Platform console">{children}</AppShell>
    </RequireSession>
  );
}
