'use client';

import Link from 'next/link';
import { RequireModule } from '@workora/shared/components/access/access';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { formatDate } from '@workora/shared/lib/utils';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { todayIst } from '@/features/onboarding/format';
import { TrainingRecords } from '@/features/training/components/training-records';
import { seatsLabel, whenLabel } from '@/features/training/format';
import { useMyTraining } from '@/features/training/hooks/useTraining';
import { TrainingCategory, TrainingMode } from '@/features/training/types';

function MyTraining() {
  const { data, error, isLoading, mutate } = useMyTraining(true);
  const header = <PageHeader title="My training" description="Programs you are in, what you completed, and programs open for sign-up." />;
  if (error) return <>{header}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{header}<Skeleton className="h-40" /></>;

  const today = todayIst();
  const toRate = data.records.filter((r) => r.enrollment.actions.giveFeedback).length;

  return (
    <>
      {header}
      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="My programs" description={toRate > 0 ? `${toRate} ${toRate === 1 ? 'program is' : 'programs are'} waiting for your rating.` : undefined} />
          <CardBody>
            {data.records.length === 0
              ? <EmptyState title="No training yet" description="Programs you are nominated for or sign up for show here." />
              : <TrainingRecords records={data.records} />}
          </CardBody>
        </Card>
        <Card className="self-start">
          <CardHeader title="Open for sign-up" />
          <CardBody>
            {data.signUps.length === 0 ? <p className="text-sm text-slate-500">Nothing is open for sign-up right now.</p> : (
              <ul className="space-y-3">
                {data.signUps.map((p) => (
                  <li key={p.id} className="rounded-lg border border-slate-200 p-3 dark:border-slate-800">
                    <Link href={`/app/training/${p.id}`} className="text-sm font-medium text-brand-600 hover:underline">{p.title}</Link>
                    <p className="mt-0.5 text-xs text-slate-500">{formatDate(p.startDate)} · {whenLabel(p, today)}</p>
                    <p className="text-xs text-slate-500">
                      {TrainingCategory[p.category]} · {TrainingMode[p.mode]} · {p.seatsLeft == null ? seatsLabel(p) : p.seatsLeft === 0 ? 'Full' : p.seatsLeft === 1 ? '1 seat left' : `${p.seatsLeft} seats left`}
                    </p>
                  </li>
                ))}
              </ul>
            )}
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Performance}>
      {linked ? <MyTraining /> : <><PageHeader title="My training" /><NotLinked /></>}
    </RequireModule>
  );
}
