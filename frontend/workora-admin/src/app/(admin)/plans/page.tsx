'use client';

import { Badge } from '@workora/shared/components/ui/badge';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { usePlans } from '@/features/platform/hooks/usePlatform';
import { BillingCycle, type Plan } from '@/features/platform/types';
import { formatNumber } from '@workora/shared/lib/utils';

const columns: Column<Plan>[] = [
  { key: 'name', header: 'Plan', cell: (p) => <div><p className="font-medium text-slate-900 dark:text-slate-100">{p.name}</p><p className="text-xs text-slate-500">{p.code}</p></div> },
  { key: 'price', header: 'Price', cell: (p) => `${formatNumber(p.price)} / ${BillingCycle[p.billingCycle] ?? p.billingCycle}` },
  { key: 'seats', header: 'Employees', cell: (p) => (p.maxEmployees ? formatNumber(p.maxEmployees) : 'Unlimited') },
  { key: 'companies', header: 'Companies', cell: (p) => (p.maxCompanies ? formatNumber(p.maxCompanies) : 'Unlimited') },
  { key: 'modules', header: 'Modules', cell: (p) => <span title={p.modules.join(', ')}>{p.modules.length}</span> },
  { key: 'trial', header: 'Trial', cell: (p) => (p.trialDays ? `${p.trialDays} days` : '—') },
  { key: 'status', header: 'Status', cell: (p) => <div className="flex gap-1"><Badge tone={p.isActive ? 'success' : 'neutral'}>{p.isActive ? 'Active' : 'Inactive'}</Badge>{!p.isPublic && <Badge>Private</Badge>}</div> },
];

export default function PlansPage() {
  const { data, error, isLoading, mutate } = usePlans();
  return (
    <>
      <PageHeader title="Plans" description="Subscription plans and the modules each one includes." />
      <Card>
        <DataTable columns={columns} rows={data} rowKey={(p) => String(p.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      </Card>
    </>
  );
}
