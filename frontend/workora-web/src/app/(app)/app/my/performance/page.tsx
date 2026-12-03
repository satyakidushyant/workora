'use client';

import { Plus } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { GoalFormModal } from '@/features/performance/components/goal-modals';
import { GoalList } from '@/features/performance/components/goal-list';
import { RatingDisplay, ReviewStatusBadge } from '@/features/performance/components/review-bits';
import { useMyGoals, useMyReviews } from '@/features/performance/hooks/usePerformance';

function MyReviews() {
  const { data, error, isLoading, mutate } = useMyReviews();
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <Skeleton className="m-4 h-24" />;
  if (data.length === 0) return <EmptyState title="No reviews yet" description="HR adds you to a review cycle when one starts." />;
  return (
    <ul className="divide-y divide-slate-100 dark:divide-slate-800">
      {data.map((r) => (
        <li key={r.id}>
          <Link href={`/app/performance/reviews/${r.id}?from=my`} className="flex flex-wrap items-center justify-between gap-3 p-4 hover:bg-slate-50 dark:hover:bg-slate-800/50">
            <span>
              <span className="block font-medium text-slate-900 dark:text-slate-100">{r.cycleName}</span>
              <span className="block text-xs text-slate-500">{formatDate(r.periodStart)} – {formatDate(r.periodEnd)} · due {formatDate(r.dueDate)}</span>
            </span>
            <span className="flex items-center gap-3">
              {r.actions.selfReview && <span className="text-sm font-medium text-brand-600">Write your self review</span>}
              {r.finalRating && <RatingDisplay rating={r.finalRating} />}
              <ReviewStatusBadge status={r.status} />
            </span>
          </Link>
        </li>
      ))}
    </ul>
  );
}

function MyGoals() {
  const { data, error, isLoading, mutate } = useMyGoals();
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <Skeleton className="m-4 h-24" />;
  return <GoalList goals={data} empty="Set a goal to track what you are working towards." />;
}

function MyPerformance() {
  const [adding, setAdding] = useState(false);
  return (
    <>
      <PageHeader title="My performance" description="Your reviews and the goals you are working towards." />
      <Card>
        <CardHeader title="Reviews" />
        <MyReviews />
      </Card>
      <Card className="mt-6">
        <CardHeader title="Goals" actions={<Button size="sm" onClick={() => setAdding(true)}><Plus className="h-4 w-4" aria-hidden /> New goal</Button>} />
        <MyGoals />
      </Card>
      <GoalFormModal open={adding} onOpenChange={setAdding} />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Performance}>
      <RequirePermission permission={Permissions.PerformanceSelf}>
        {linked ? <MyPerformance /> : <><PageHeader title="My performance" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
