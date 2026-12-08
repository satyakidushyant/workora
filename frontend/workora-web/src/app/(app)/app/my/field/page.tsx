'use client';

import { format, parseISO } from 'date-fns';
import { LogIn, LogOut, Navigation } from 'lucide-react';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { CheckInModal } from '@/features/field/components/check-in-modal';
import { CheckOutModal } from '@/features/field/components/check-out-modal';
import { DaySummary } from '@/features/field/components/day-summary';
import { RouteMap } from '@/features/field/components/route-map';
import { MyTravelCard } from '@/features/field/components/travel-allowance';
import { VisitList } from '@/features/field/components/visit-list';
import { dayOf, duration, locationError, timeOf } from '@/features/field/format';
import { useLocationSharing, useMyFieldDay } from '@/features/field/hooks/useField';
import { FieldMessages as Msg } from '@/features/field/messages';
import type { FieldVisit } from '@/features/field/types';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';

function MyField() {
  const today = dayOf(new Date());
  const [date, setDate] = useState(today);
  const [checkingIn, setCheckingIn] = useState(false);
  const [checkingOut, setCheckingOut] = useState<FieldVisit | null>(null);
  const [sharing, setSharing] = useState(false);
  const { lastSent, error: shareError } = useLocationSharing(sharing);
  const { data, error, isLoading, mutate } = useMyFieldDay(date);
  const now = new Date();
  const open = data?.openVisit ?? null;
  const openEarlier = open && dayOf(parseISO(open.checkInAt)) !== today;

  return (
    <>
      <PageHeader title={Msg.MyTitle} description={Msg.MyDescription}
        actions={!open && data && <Button onClick={() => setCheckingIn(true)}><LogIn className="h-4 w-4" aria-hidden /> {Msg.CheckIn}</Button>} />

      <div className="grid gap-6 lg:grid-cols-[1fr_20rem]">
        <div className="space-y-6">
          {open ? (
            <Card className="flex flex-wrap items-center gap-4 border-emerald-200 p-5 dark:border-emerald-900">
              <div className="min-w-0 flex-1">
                <p className="text-sm font-medium text-emerald-700 dark:text-emerald-400">{Msg.OnVisit}</p>
                <p className="text-lg font-semibold text-slate-900 dark:text-slate-100">{Msg.At(open.clientName)}</p>
                <p className="text-sm text-slate-500">{open.purpose} · {Msg.Since(timeOf(open.checkInAt))} ({duration(open.checkInAt, now.toISOString())})</p>
                {openEarlier && <p className="mt-1 text-sm text-amber-700 dark:text-amber-400">{Msg.OpenFromEarlier}</p>}
              </div>
              <Button onClick={() => setCheckingOut(open)}><LogOut className="h-4 w-4" aria-hidden /> {Msg.CheckOut}</Button>
            </Card>
          ) : data && (
            <Card className="p-5">
              <p className="font-medium text-slate-900 dark:text-slate-100">{Msg.NotOnVisit}</p>
              <p className="text-sm text-slate-500">{Msg.NotOnVisitHint}</p>
            </Card>
          )}

          <div className="flex items-end gap-3">
            <Field label={Msg.Date} htmlFor="fd-date">
              <Input id="fd-date" type="date" className="w-44" max={today} value={date} onChange={(e) => setDate(e.target.value || today)} />
            </Field>
          </div>

          {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
            : isLoading || !data ? <Skeleton className="h-48 w-full" />
            : (
              <>
                <DaySummary day={data} now={now} />
                <Card>
                  <CardHeader title={date === today ? Msg.Today : format(parseISO(date), 'EEEE, d MMMM')} />
                  <div className="px-5 pb-2"><VisitList visits={data.visits} now={now} editable /></div>
                </Card>
              </>
            )}
        </div>

        <aside className="space-y-4">
          <Card className="p-5">
            <h2 className="mb-3 flex items-center gap-2 text-sm font-semibold text-slate-900 dark:text-slate-100"><Navigation className="h-4 w-4" aria-hidden /> {Msg.Route}</h2>
            {data ? <RouteMap points={data.points} height={220} /> : <Skeleton className="h-40 w-full" />}
          </Card>
          <Card className="space-y-2 p-5">
            <Checkbox label={Msg.ShareLocation} checked={sharing} onChange={(e) => setSharing(e.target.checked)} hint={Msg.ShareHelp} />
            {sharing && !shareError && <p className="text-sm text-emerald-700 dark:text-emerald-400" aria-live="polite">
              {Msg.Sharing}{lastSent ? `, ${Msg.LastSent(timeOf(lastSent))}` : ` — ${Msg.Waiting}`}</p>}
            {sharing && shareError && <Alert tone="warning" title={locationError(shareError === 'unsupported' ? 'unsupported' : Number(shareError))} />}
          </Card>
          <MyTravelCard />
        </aside>
      </div>

      <CheckInModal open={checkingIn} onOpenChange={setCheckingIn} />
      <CheckOutModal visit={checkingOut} onOpenChange={(v) => !v && setCheckingOut(null)} />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.FieldTracking}>
      <RequirePermission permission={Permissions.FieldTrack}>
        {linked ? <MyField /> : <><PageHeader title={Msg.MyTitle} /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
