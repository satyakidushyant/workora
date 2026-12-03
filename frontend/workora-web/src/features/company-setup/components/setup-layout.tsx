'use client';

import type { ReactNode } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Alert } from '@workora/shared/components/ui/feedback';
import { useSessionStore } from '@workora/shared/store/session.store';

/** Guard + "which company" note shared by the company setup pages. */
export function SetupGuard({ module, permission, children }: { module: string; permission: string; children: ReactNode }) {
  return (
    <RequireModule module={module}>
      <RequirePermission permission={permission}>{children}</RequirePermission>
    </RequireModule>
  );
}

export function CompanyNote() {
  const company = useSessionStore((s) => s.me?.activeCompany);
  const many = useSessionStore((s) => (s.me?.companies.length ?? 0) > 1);
  if (!company || !many) return null;
  return (
    <div className="mb-4">
      <Alert tone="info" title={`Showing ${company.name}`}>Each company has its own list. Switch company at the top to edit another one.</Alert>
    </div>
  );
}
