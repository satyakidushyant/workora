'use client';

import { Alert } from '@workora/shared/components/ui/feedback';
import { PageHeader } from '@workora/shared/components/ui/card';
import { useSessionStore } from '@workora/shared/store/session.store';

/** Where a TenantAdmin lands when the organization is suspended. */
export default function BillingStatusPage() {
  const me = useSessionStore((s) => s.me);
  return (
    <>
      <PageHeader title="Organization suspended" />
      <Alert tone="danger" title={`${me?.tenant?.name ?? 'Your organization'} is suspended`}>
        Users cannot work in it until it is reactivated. Contact Workora support to resolve billing or account issues.
      </Alert>
    </>
  );
}
