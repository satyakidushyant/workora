'use client';

import type { ReactNode } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';

export default function ExitsLayout({ children }: { children: ReactNode }) {
  return (
    <RequireModule module={ModuleCodes.Lifecycle}>
      <RequirePermission permission={Permissions.ExitsView}>{children}</RequirePermission>
    </RequireModule>
  );
}
