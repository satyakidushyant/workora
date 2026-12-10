'use client';

import { RefreshCw } from 'lucide-react';
import { useState } from 'react';
import { Badge, statusTone } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { moduleLabel } from '@workora/shared/constants/modules';
import { formatNumber } from '@workora/shared/lib/utils';
import { usePlatformMetrics } from '@/features/platform/hooks/usePlatform';
import { DashboardMessages as M } from '@/features/platform/messages';
import type { PlatformMetrics } from '@/features/platform/types';

type PlanRow = PlatformMetrics['plans'][number];
const money = (n: number) => n.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const percent = (part: number, whole: number) => (whole > 0 ? Math.round((part / whole) * 100) : 0);

const planColumns: Column<PlanRow>[] = [
  { key: 'plan', header: M.Plan, cell: (p) => <span className="font-medium text-slate-900 dark:text-slate-100">{p.planName}</span> },
  { key: 'orgs', header: M.PlanOrgs, className: 'text-right tabular-nums', cell: (p) => formatNumber(p.organizations) },
  { key: 'mrr', header: M.PlanMrr, className: 'text-right tabular-nums', cell: (p) => money(p.monthlyRecurringRevenue) },
  { key: 'seats', header: M.PlanSeats, className: 'text-right tabular-nums', cell: (p) => `${formatNumber(p.seatsUsed)} / ${formatNumber(p.seatsSold)}` },
];

/** One horizontal bar per module; the count is always written, so the bar is never the only cue. */
function ModuleBars({ usage, total }: { usage: PlatformMetrics['moduleUsage']; total: number }) {
  const [all, setAll] = useState(false);
  const shown = all ? usage : usage.slice(0, 12);
  return (
    <>
      <ul className="space-y-2">
        {shown.map((m) => (
          <li key={m.moduleCode} className="grid grid-cols-[10rem_1fr_3rem] items-center gap-3 text-sm">
            <span className="truncate text-slate-700 dark:text-slate-300" title={m.moduleCode}>{moduleLabel(m.moduleCode)}</span>
            <span className="h-2 rounded bg-slate-100 dark:bg-slate-800" aria-hidden>
              <span className="block h-2 rounded bg-brand-500" style={{ width: `${percent(m.organizations, total)}%` }} />
            </span>
            <span className="text-right tabular-nums text-slate-600 dark:text-slate-400">{formatNumber(m.organizations)}</span>
          </li>
        ))}
      </ul>
      {usage.length > 12 && (
        <Button className="mt-3" size="sm" variant="ghost" onClick={() => setAll(!all)}>{all ? M.ShowFewer : M.ShowAll(usage.length)}</Button>
      )}
    </>
  );
}

export default function PlatformDashboardPage() {
  const { data, error, isLoading, mutate, isValidating } = usePlatformMetrics();
  return (
    <>
      <PageHeader title={M.Title} description={M.Description}
        actions={<Button variant="secondary" onClick={() => mutate()} loading={isValidating && !isLoading}><RefreshCw className="h-4 w-4" aria-hidden /> {M.Refresh}</Button>} />
      {error ? (
        <ErrorState message={error.message} onRetry={() => mutate()} />
      ) : isLoading || !data ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">{Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-28" />)}</div>
      ) : (
        <Dashboard data={data} />
      )}
    </>
  );
}

function Dashboard({ data }: { data: PlatformMetrics }) {
  const live = data.plans.reduce((n, p) => n + p.organizations, 0);
  const h = data.health;
  return (
    <div className="space-y-6">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Stat label={M.Mrr} value={money(data.monthlyRecurringRevenue)} hint={M.MrrHint(data.payingOrganizations)} />
        <Stat label={M.Organizations} value={formatNumber(data.totalOrganizations)} hint={M.OrganizationsHint(data.activeOrganizations, data.trialOrganizations)} />
        <Stat label={M.Seats} value={`${formatNumber(data.seatsUsed)} (${percent(data.seatsUsed, data.seatsSold)}%)`} hint={M.SeatsHint(data.seatsSold)} />
        <Stat label={M.Users} value={formatNumber(data.totalSystemUsers)} hint={M.UsersHint(data.platformStaff)} />
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <Card>
          <CardHeader title={M.ByStatus} />
          <CardBody>
            {data.organizationsByStatus.length === 0 ? <p className="text-sm text-slate-500">{M.NoOrganizations}</p> : (
              <ul className="space-y-2">
                {data.organizationsByStatus.map((s) => (
                  <li key={s.status} className="flex items-center justify-between text-sm">
                    <Badge tone={statusTone(s.status)}>{s.status}</Badge>
                    <span className="tabular-nums text-slate-700 dark:text-slate-300">{formatNumber(s.count)}</span>
                  </li>
                ))}
              </ul>
            )}
          </CardBody>
        </Card>
        <Card className="lg:col-span-2">
          <CardHeader title={M.ByPlan} />
          <DataTable columns={planColumns} rows={data.plans} rowKey={(p) => p.planName} empty={<p className="p-5 text-sm text-slate-500">{M.NoPlans}</p>} />
        </Card>
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title={M.Modules} description={M.ModulesHint} />
          <CardBody><ModuleBars usage={data.moduleUsage} total={live} /></CardBody>
        </Card>
        <Card>
          <CardHeader title={M.Health} description={M.HealthHint}
            actions={<Badge tone={h.isHealthy ? 'success' : 'warning'}>{h.isHealthy ? M.Healthy : M.NeedsAttention}</Badge>} />
          <CardBody>
            <DefinitionList items={[
              { label: M.EmailsPending, value: formatNumber(h.emailsPending) },
              { label: M.EmailsFailed, value: formatNumber(h.emailsFailed) },
              { label: M.SmsPending, value: formatNumber(h.smsPending) },
              { label: M.SmsFailed, value: formatNumber(h.smsFailed) },
              { label: M.OldestEmail, value: h.oldestPendingEmailMinutes == null ? M.None : M.Minutes(h.oldestPendingEmailMinutes) },
            ]} />
          </CardBody>
        </Card>
      </div>
    </div>
  );
}
