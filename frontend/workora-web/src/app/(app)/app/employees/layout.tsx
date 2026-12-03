'use client';

import type { ReactNode } from 'react';
import { RequireModule, RequirePermission } from '@/components/access/access';
import { ModuleCodes } from '@/constants/modules';
import { Permissions } from '@/constants/permissions';

export default function EmployeesLayout({ children }: { children: ReactNode }) {
  return (
    <RequireModule module={ModuleCodes.Employee}>
      <RequirePermission permission={Permissions.EmployeesView}>{children}</RequirePermission>
    </RequireModule>
  );
}
