'use client';

import type { ReactNode } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Permissions } from '@workora/shared/constants/permissions';

export default function SettingsLayout({ children }: { children: ReactNode }) {
  return <RequirePermission permission={Permissions.SettingsView}>{children}</RequirePermission>;
}
