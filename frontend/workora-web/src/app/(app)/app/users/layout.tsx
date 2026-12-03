'use client';

import type { ReactNode } from 'react';
import { RequireModule, RequirePermission } from '@/components/access/access';
import { ModuleCodes } from '@/constants/modules';
import { Permissions } from '@/constants/permissions';

export default function UsersLayout({ children }: { children: ReactNode }) {
  return (
    <RequireModule module={ModuleCodes.Users}>
      <RequirePermission permission={Permissions.UsersView}>{children}</RequirePermission>
    </RequireModule>
  );
}
