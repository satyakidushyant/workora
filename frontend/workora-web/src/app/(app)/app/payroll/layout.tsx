'use client';

import type { ReactNode } from 'react';
import { RequireModule } from '@workora/shared/components/access/access';
import { ModuleCodes } from '@workora/shared/constants/modules';

export default function PayrollLayout({ children }: { children: ReactNode }) {
  return <RequireModule module={ModuleCodes.Payroll}>{children}</RequireModule>;
}
