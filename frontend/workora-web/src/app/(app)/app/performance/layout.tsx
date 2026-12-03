'use client';

import type { ReactNode } from 'react';
import { RequireModule } from '@workora/shared/components/access/access';
import { ModuleCodes } from '@workora/shared/constants/modules';

export default function PerformanceLayout({ children }: { children: ReactNode }) {
  return <RequireModule module={ModuleCodes.Performance}>{children}</RequireModule>;
}
