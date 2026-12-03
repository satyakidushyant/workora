'use client';

import useSWR from 'swr';
import { Can } from '@workora/shared/components/access/access';
import { PageHeader, Stat } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { dashboardService } from '@/features/dashboard/services/dashboard.service';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { keys } from '@/lib/swr-keys';
import { formatNumber } from '@workora/shared/lib/utils';
import { useSessionStore } from '@workora/shared/store/session.store';

function Summary() {
  const company = useActiveCompanyUuid();
  const { data, error, isLoading, mutate } = useSWR(keys.dashboard(company), dashboardService.summary);
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">{Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-28" />)}</div>;
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
      <Stat label="Employees" value={formatNumber(data.totalEmployees)} hint={`${formatNumber(data.activeEmployees)} active`} />
      <Stat label="Present today" value={formatNumber(data.presentToday)} />
      <Stat label="On leave today" value={formatNumber(data.onLeaveToday)} />
      <Can permission={Permissions.PayrollView} fallback={<Stat label="Monthly payroll" value="—" hint="Needs payroll access" />}>
        <Stat label="Monthly payroll" value={formatNumber(data.monthlyPayrollCost)} />
      </Can>
    </div>
  );
}

export default function DashboardPage() {
  const me = useSessionStore((s) => s.me);
  const canView = useHasPermission(Permissions.DashboardView);
  return (
    <>
      <PageHeader title={`Welcome, ${me?.firstName ?? ''}`} description={me?.activeCompany ? `${me.activeCompany.name} · ${me.tenant?.name ?? ''}` : undefined} />
      {canView ? <Summary /> : <p className="text-sm text-slate-500">Use the menu to get started.</p>}
    </>
  );
}
