'use client';

import type { ReactNode } from 'react';
import { RequireModule } from '@workora/shared/components/access/access';
import { ModuleCodes } from '@workora/shared/constants/modules';

/** Each leave page checks its own permission: employees who can only apply see just "My leave". */
export default function LeaveLayout({ children }: { children: ReactNode }) {
  return <RequireModule module={ModuleCodes.LeaveManagement}>{children}</RequireModule>;
}
