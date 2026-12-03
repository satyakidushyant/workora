'use client';

import type { ReactNode } from 'react';
import { RequireModule, RequirePermission } from '@/components/access/access';
import { ModuleCodes } from '@/constants/modules';
import { Permissions } from '@/constants/permissions';

export default function RolesLayout({ children }: { children: ReactNode }) {
  return (
    <RequireModule module={ModuleCodes.Roles}>
      <RequirePermission permission={Permissions.RolesView}>{children}</RequirePermission>
    </RequireModule>
  );
}
