'use client';

import { Play } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Skeleton } from '@workora/shared/components/ui/feedback';
import { formatDate } from '@workora/shared/lib/utils';
import { useEmployeeOnboarding } from '../hooks/useOnboarding';
import { OnboardingProgress, OnboardingStatusBadge } from './badges';
import { StartOnboardingModal } from './start-onboarding-modal';

/** Onboarding of one employee, on their profile. Hidden when the caller may not see it. */
export function EmployeeOnboardingCard({ employeeId, firstName, fullName }: { employeeId: number; firstName: string; fullName: string }) {
  const { data, error } = useEmployeeOnboarding(employeeId, true);
  const [starting, setStarting] = useState(false);
  if (error) return null;
  const o = data?.onboarding?.onboarding;
  if (data && !o && !data.canStart) return null;

  return (
    <Card>
      <CardHeader title="Onboarding" actions={o && <OnboardingStatusBadge status={o.status} />} />
      <CardBody>
        {!data ? <Skeleton className="h-10" /> : !o ? (
          <div className="flex flex-wrap items-center justify-between gap-3">
            <p className="text-sm text-slate-500">{firstName} has no onboarding yet.</p>
            <Button size="sm" onClick={() => setStarting(true)}><Play className="h-4 w-4" aria-hidden /> Start onboarding</Button>
          </div>
        ) : (
          <div className="space-y-3 text-sm">
            <OnboardingProgress done={o.done} total={o.total} />
            <p className="text-slate-500">
              Joining {formatDate(o.startDate)}
              {o.status === 1 && o.toCheck > 0 && <> · {o.toCheck} {o.toCheck === 1 ? 'document' : 'documents'} to check</>}
              {o.status === 1 && o.overdue > 0 && <span className="text-red-600 dark:text-red-400"> · {o.overdue} late</span>}
              {o.status === 3 && o.cancelReason && <> · Cancelled: {o.cancelReason}</>}
            </p>
            <div className="flex flex-wrap items-center gap-3">
              <Link href={`/app/onboarding/${o.id}`} className="font-medium text-brand-600 hover:underline">Open checklist</Link>
              {data.canStart && <Button size="sm" variant="secondary" onClick={() => setStarting(true)}>Start again</Button>}
            </div>
          </div>
        )}
      </CardBody>
      <StartOnboardingModal employeeId={employeeId} employeeName={fullName} open={starting} onOpenChange={setStarting} />
    </Card>
  );
}
