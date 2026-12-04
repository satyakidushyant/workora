'use client';

import { RequireModule } from '@workora/shared/components/access/access';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { formatDate } from '@workora/shared/lib/utils';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { OnboardingProgress } from '@/features/onboarding/components/badges';
import { OnboardingItems } from '@/features/onboarding/components/onboarding-items';
import { useMyOnboarding } from '@/features/onboarding/hooks/useOnboarding';

function MyOnboarding() {
  const { data, error, isLoading, mutate } = useMyOnboarding(true);
  const header = <PageHeader title="My onboarding" description="Everything to sort out when you join: documents to hand in and what HR, IT and your manager set up for you." />;
  if (error) return <>{header}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{header}<Skeleton className="h-40" /></>;

  const detail = data.onboarding;
  if (!detail || detail.onboarding.status === 3) {
    return <>{header}<Card><EmptyState title="Nothing to do" description="You have no onboarding. HR starts one when you join." /></Card></>;
  }

  const o = detail.onboarding;
  const mine = detail.items.filter((i) => i.owner === 5 && (i.status === 1 || i.status === 2));
  const toHandIn = mine.filter((i) => i.status === 1).length;

  return (
    <>
      {header}
      {o.status === 2
        ? <div className="mb-4"><Alert tone="info" title="Onboarding complete">Everything was done on {formatDate(o.completedAt)}. Welcome aboard.</Alert></div>
        : toHandIn > 0 && <div className="mb-4"><Alert tone="warning" title={`${toHandIn} ${toHandIn === 1 ? 'thing is' : 'things are'} waiting for you`}>Hand in the documents below. HR checks each one.</Alert></div>}
      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="Checklist" />
          <CardBody><OnboardingItems detail={detail} /></CardBody>
        </Card>
        <Card className="self-start">
          <CardHeader title="Progress" />
          <CardBody className="space-y-3 text-sm">
            <OnboardingProgress done={o.done} total={o.total} />
            <p className="text-slate-500">Joining date {formatDate(o.startDate)}</p>
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Onboarding}>
      {linked ? <MyOnboarding /> : <><PageHeader title="My onboarding" /><NotLinked /></>}
    </RequireModule>
  );
}
