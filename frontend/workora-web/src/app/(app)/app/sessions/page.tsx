import { SessionsCard } from '@workora/shared/components/account/sessions-card';
import { PageHeader } from '@workora/shared/components/ui/card';

/** The signed-in user's devices (FR-03.6). */
export default function SessionsPage() {
  return (
    <>
      <PageHeader title="Signed-in devices" description="Where your Workora account is signed in. Signing a device out ends its session at once." />
      <div className="max-w-3xl"><SessionsCard /></div>
    </>
  );
}
