'use client';

import { DoorOpen } from 'lucide-react';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { ExitChecklist } from '@/features/exits/components/exit-checklist';
import { ExitStatusBadge } from '@/features/exits/components/exit-status';
import { ResignModal } from '@/features/exits/components/resign-modal';
import { useMyExit, useRefreshExits } from '@/features/exits/hooks/useExits';
import { ExitMessages as Msg, ExitTypeLabels } from '@/features/exits/messages';
import { exitsService as svc } from '@/features/exits/services/exits.service';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';

function MyExit() {
  const { data, error, mutate } = useMyExit();
  const refresh = useRefreshExits();
  const [resigning, setResigning] = useState(false);
  const [busy, setBusy] = useState(false);
  const x = data?.exit;
  const current = x && x.status !== 4 ? x : null;

  const withdraw = async () => {
    setBusy(true);
    try {
      await svc.withdrawMine();
      toast.success(Msg.MineWithdrawn);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader title={Msg.MyTitle} description={Msg.MyDescription}
        actions={data?.canResign ? <Button variant="secondary" onClick={() => setResigning(true)}><DoorOpen className="h-4 w-4" aria-hidden /> {Msg.Resign}</Button> : undefined} />
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : !data ? <Skeleton className="h-48" /> :
        !current ? <Card><EmptyState icon={<DoorOpen className="h-6 w-6" aria-hidden />} title={Msg.NoExit} description={Msg.NoExitHint} /></Card> : (
          <Card>
            <CardHeader title={<span className="flex items-center gap-2">{ExitTypeLabels[current.type]} <ExitStatusBadge status={current.status} /></span>}
              description={Msg.SubmittedBy(current.submittedByName, formatDate(current.submittedAt.slice(0, 10)))}
              actions={data.canWithdraw ? <Button variant="ghost" onClick={withdraw} loading={busy}>{Msg.WithdrawMine}</Button> : undefined} />
            <CardBody className="space-y-4">
              <dl className="grid gap-3 text-sm sm:grid-cols-2">
                <div><dt className="text-slate-500">{Msg.YourLastDay}</dt><dd className="font-medium text-slate-900 dark:text-slate-100">{formatDate(current.lastWorkingDay)}</dd></div>
                <div><dt className="text-slate-500">{Msg.Reason}</dt><dd className="text-slate-900 dark:text-slate-100">{current.reason}</dd></div>
              </dl>
              {current.status === 1 && <Alert tone="info" title={Msg.WaitingNote} />}
              {current.status === 3 && <Alert tone="info" title={Msg.LeftNote} />}
              {current.requestedLastDay !== current.lastWorkingDay && <p className="text-sm text-slate-500">{Msg.AskedFor(formatDate(current.requestedLastDay))}</p>}
              {current.status !== 1 && (
                <section className="space-y-2">
                  <h3 className="text-sm font-medium text-slate-900 dark:text-slate-100">{Msg.Clearance} <span className="font-normal text-slate-500">{Msg.Steps(current.stepsDone, current.items.length)}</span></h3>
                  <ExitChecklist exit={current} />
                </section>
              )}
            </CardBody>
          </Card>
        )}
      <ResignModal open={resigning} onOpenChange={setResigning} />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Lifecycle}>
      <RequirePermission permission={Permissions.ExitsSelf}>
        {linked ? <MyExit /> : <><PageHeader title={Msg.MyTitle} /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
