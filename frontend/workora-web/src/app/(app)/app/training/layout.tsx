'use client';

import type { ReactNode } from 'react';
import { RequireModule } from '@workora/shared/components/access/access';
import { ModuleCodes } from '@workora/shared/constants/modules';

/** Training has no module code of its own; it comes with Performance. */
export default function TrainingLayout({ children }: { children: ReactNode }) {
  return <RequireModule module={ModuleCodes.Performance}>{children}</RequireModule>;
}
