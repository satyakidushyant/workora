'use client';

import useSWR from 'swr';
import { PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { useSessionStore } from '@workora/shared/store/session.store';
import { EmployeeDashboard } from '@/features/dashboard/components/employee-dashboard';
import { CompanyKpiTiles, OrganizationCard, PendingCard } from '@/features/dashboard/components/organization-dashboard';
import { dashboardService } from '@/features/dashboard/services/dashboard.service';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';

function Overview() {
  const company = useActiveCompanyUuid();
  const { data, error, isLoading, mutate } = useSWR(keys.dashboard(company), dashboardService.overview);
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) {
    return <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-5">{Array.from({ length: 5 }, (_, i) => <Skeleton key={i} className="h-28" />)}</div>;
  }
  return (
    <div className="space-y-6">
      <CompanyKpiTiles k={data.company} />
      <div className={data.organization ? 'grid gap-6 lg:grid-cols-[1fr_2fr]' : 'max-w-xl'}>
        <PendingCard k={data.company} />
        {data.organization && <OrganizationCard o={data.organization} />}
      </div>
    </div>
  );
}

function greeting(hour: number) {
  if (hour < 12) return 'Good morning';
  if (hour < 17) return 'Good afternoon';
  return 'Good evening';
}

/** Dashboard per tier (FR-AC.11): the admin tier sees the organization dashboard, and anyone linked to an employee their own day. */
export default function DashboardPage() {
  const me = useSessionStore((s) => s.me);
  const adminTier = useHasPermission(Permissions.DashboardView);
  const linked = useIsEmployee();
  return (
    <>
      <PageHeader title={`${greeting(new Date().getHours())}${me?.firstName ? `, ${me.firstName}` : ''}`}
        description={me?.activeCompany ? `${me.activeCompany.name} · ${me.tenant?.name ?? ''}` : undefined} />
      {adminTier ? (
        <div className="space-y-10">
          <Overview />
          {linked && (
            <section aria-labelledby="your-day" className="space-y-4">
              <h2 id="your-day" className="text-base font-semibold text-slate-900 dark:text-slate-100">Your day</h2>
              <EmployeeDashboard />
            </section>
          )}
        </div>
      ) : (
        <EmployeeDashboard />
      )}
    </>
  );
}
