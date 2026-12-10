'use client';

import useSWR from 'swr';
import { PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { useSessionStore } from '@workora/shared/store/session.store';
import { CompanyKpiTiles, OrganizationCard, PendingCard } from '@/features/dashboard/components/organization-dashboard';
import { dashboardService } from '@/features/dashboard/services/dashboard.service';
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

export default function DashboardPage() {
  const me = useSessionStore((s) => s.me);
  const canView = useHasPermission(Permissions.DashboardView);
  return (
    <>
      <PageHeader title={`Welcome, ${me?.firstName ?? ''}`} description={me?.activeCompany ? `${me.activeCompany.name} · ${me.tenant?.name ?? ''}` : undefined} />
      {canView ? <Overview /> : <p className="text-sm text-slate-500">Use the menu to get started.</p>}
    </>
  );
}
