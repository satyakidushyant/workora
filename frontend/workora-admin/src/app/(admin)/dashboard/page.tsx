'use client';

import { PageHeader, Stat } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { usePlatformMetrics } from '@/features/platform/hooks/usePlatform';
import { formatNumber } from '@workora/shared/lib/utils';

export default function PlatformDashboardPage() {
  const { data, error, isLoading, mutate } = usePlatformMetrics();
  return (
    <>
      <PageHeader title="Platform overview" description="Organizations, users and plans across Workora." />
      {error ? (
        <ErrorState message={error.message} onRetry={() => mutate()} />
      ) : isLoading || !data ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">{Array.from({ length: 6 }, (_, i) => <Skeleton key={i} className="h-28" />)}</div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <Stat label="Organizations" value={formatNumber(data.totalOrganizations)} />
          <Stat label="Active organizations" value={formatNumber(data.activeOrganizations)} />
          <Stat label="Suspended organizations" value={formatNumber(data.suspendedOrganizations)} />
          <Stat label="Users" value={formatNumber(data.totalSystemUsers)} />
          <Stat label="Employees" value={formatNumber(data.totalEmployees)} />
          <Stat label="Active plans" value={formatNumber(data.activeSubscriptionPlans)} />
        </div>
      )}
    </>
  );
}
