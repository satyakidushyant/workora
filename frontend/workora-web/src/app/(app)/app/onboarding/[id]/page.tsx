'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { use } from 'react';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { OnboardingActionButtons } from '@/features/onboarding/components/onboarding-actions';
import { OnboardingItems } from '@/features/onboarding/components/onboarding-items';
import { OnboardingProgress, OnboardingStatusBadge } from '@/features/onboarding/components/badges';
import { useOnboarding } from '@/features/onboarding/hooks/useOnboarding';

function OnboardingPage({ id }: { id: string }) {
  const { data, error, isLoading, mutate } = useOnboarding(id);
  const canView = useHasPermission(Permissions.OnboardingView);
  const toList = canView && !data?.isSelf;

  const back = (
    <Link href={toList ? '/app/onboarding' : '/app/my/onboarding'} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
      <ArrowLeft className="h-4 w-4" /> {toList ? 'Onboarding' : 'My onboarding'}
    </Link>
  );
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const o = data.onboarding;
  return (
    <>
      {back}
      <PageHeader title={o.employeeName}
        description={<span className="flex flex-wrap items-center gap-2"><span className="text-sm text-slate-500">{o.employeeCode}</span><OnboardingStatusBadge status={o.status} /></span>}
        actions={<OnboardingActionButtons detail={data} />} />
      {o.status === 3 && <div className="mb-4"><Alert tone="warning" title="This onboarding was cancelled">{o.cancelReason}</Alert></div>}

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="Checklist" description={o.toCheck > 0 ? `${o.toCheck} ${o.toCheck === 1 ? 'document is' : 'documents are'} waiting for a check.` : undefined} />
          <CardBody><OnboardingItems detail={data} /></CardBody>
        </Card>
        <Card className="self-start">
          <CardHeader title="Details" />
          <CardBody className="space-y-4">
            <OnboardingProgress done={o.done} total={o.total} />
            <DefinitionList items={[
              ...(data.isSelf ? [] : [{ label: 'Employee', value: <Link href={`/app/employees/${o.employeeId}`} className="text-brand-600 hover:underline">{o.employeeName}</Link> }]),
              ...(o.designationTitle ? [{ label: 'Designation', value: o.designationTitle }] : []),
              ...(o.departmentName ? [{ label: 'Department', value: o.departmentName }] : []),
              { label: 'Joining', value: formatDate(o.startDate) },
              ...(o.status === 1 && o.nextDueDate ? [{ label: 'Next due', value: formatDate(o.nextDueDate) }] : []),
              ...(o.overdue > 0 && o.status === 1 ? [{ label: 'Late items', value: <span className="text-red-600 dark:text-red-400">{o.overdue}</span> }] : []),
              ...(o.completedAt ? [{ label: 'Completed', value: formatDate(o.completedAt) }] : []),
            ]} />
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const canView = useHasPermission(Permissions.OnboardingView);
  if (!isUuid(id)) return <LinkOutOfDate listHref={canView ? '/app/onboarding' : '/app/my/onboarding'} listLabel={canView ? 'Onboarding' : 'My onboarding'} />;
  // No permission gate: the new joiner opens their own; the server decides who may see it.
  return <OnboardingPage id={id} />;
}
