'use client';

import useSWR from 'swr';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { useSessionStore } from '@workora/shared/store/session.store';
import { EmployeeDashboard } from '@/features/dashboard/components/employee-dashboard';
import {
  AttendanceRingCard, AttendanceStrip, HeadlineFigures, OrganizationCard, PayrollCard, PendingCard, PlanCard,
} from '@/features/dashboard/components/organization-dashboard';
import { dashboardService } from '@/features/dashboard/services/dashboard.service';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';

function greeting(hour: number) {
  if (hour < 12) return 'Good morning';
  if (hour < 17) return 'Good afternoon';
  return 'Good evening';
}

function Welcome({ figures, strip }: { figures?: React.ReactNode; strip?: React.ReactNode }) {
  const me = useSessionStore((s) => s.me);
  return (
    <section className="mb-8 space-y-8">
      <div>
        <h1 className="text-4xl font-light tracking-tight text-slate-900 sm:text-5xl dark:text-slate-50">
          {greeting(new Date().getHours())}{me?.firstName ? `, ${me.firstName}` : ''}
        </h1>
        {me?.activeCompany && <p className="mt-2 text-sm text-slate-500">{me.activeCompany.name} · {me.tenant?.name ?? ''}</p>}
      </div>
      {(figures || strip) && (
        <div className="flex flex-col gap-8 xl:flex-row xl:items-end xl:justify-between">
          <div className="min-w-0 flex-1">{strip}</div>
          {figures}
        </div>
      )}
    </section>
  );
}

function Overview() {
  const company = useActiveCompanyUuid();
  const { data, error, isLoading, mutate } = useSWR(keys.dashboard(company), dashboardService.overview);
  if (error) return <><Welcome /><ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) {
    return (
      <>
        <Welcome strip={<Skeleton className="h-16 max-w-3xl rounded-full" />} />
        <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-4">{Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-80 rounded-3xl" />)}</div>
      </>
    );
  }
  const k = data.company;
  return (
    <>
      <Welcome figures={<HeadlineFigures k={k} />} strip={<AttendanceStrip k={k} />} />
      <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-4">
        <AttendanceRingCard k={k} />
        <PayrollCard k={k} />
        {data.organization ? <PlanCard o={data.organization} /> : null}
        <div className={data.organization ? undefined : 'xl:col-span-2'}><PendingCard k={k} /></div>
      </div>
      {data.organization && <div className="mt-5"><OrganizationCard o={data.organization} /></div>}
    </>
  );
}

/** Dashboard per tier (FR-AC.11): the admin tier sees the organization dashboard, and anyone linked to an employee their own day. */
export default function DashboardPage() {
  const adminTier = useHasPermission(Permissions.DashboardView);
  const linked = useIsEmployee();
  if (!adminTier) {
    return (
      <>
        <Welcome />
        <EmployeeDashboard />
      </>
    );
  }
  return (
    <div className="space-y-12">
      <div><Overview /></div>
      {linked && (
        <section aria-labelledby="your-day" className="space-y-5">
          <h2 id="your-day" className="text-2xl font-light tracking-tight text-slate-900 dark:text-slate-100">Your day</h2>
          <EmployeeDashboard />
        </section>
      )}
    </div>
  );
}
