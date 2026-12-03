import { PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState } from '@workora/shared/components/ui/feedback';

export default function BillingPage() {
  return (
    <>
      <PageHeader title="Billing" />
      <EmptyState title="Billing is not available yet" description="Invoices and payments come with the billing integration." />
    </>
  );
}
