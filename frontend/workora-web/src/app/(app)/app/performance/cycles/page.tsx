'use client';

import { ArrowLeft, Plus } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { CycleFormModal } from '@/features/performance/components/cycle-form-modal';
import { ProgressBar } from '@/features/performance/components/review-bits';
import { cycleProgress, cycleProgressText } from '@/features/performance/format';
import { useCycles } from '@/features/performance/hooks/usePerformance';
import type { Cycle } from '@/features/performance/types';

function Cycles() {
  const router = useRouter();
  const [adding, setAdding] = useState(false);
  const { data, error, isLoading, mutate } = useCycles();

  const columns: Column<Cycle>[] = [
    { key: 'name', header: 'Cycle', cell: (c) => <span className="font-medium text-slate-900 dark:text-slate-100">{c.name}</span> },
    { key: 'period', header: 'Period', cell: (c) => `${formatDate(c.periodStart)} – ${formatDate(c.periodEnd)}` },
    { key: 'due', header: 'Due', cell: (c) => formatDate(c.dueDate) },
    { key: 'progress', header: 'Progress', cell: (c) => (
      <span><ProgressBar value={cycleProgress(c.counts)} tone={c.status === 2 ? 'success' : 'brand'} /><span className="block text-xs text-slate-500">{cycleProgressText(c.counts)}</span></span>
    ) },
    { key: 'status', header: 'Status', cell: (c) => <Badge tone={c.status === 1 ? 'info' : 'neutral'}>{c.status === 1 ? 'Open' : 'Closed'}</Badge> },
  ];

  return (
    <>
      <Link href="/app/performance" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Performance</Link>
      <PageHeader title="Review cycles" description="Each cycle reviews a period: self review, then the manager, then HR signs off."
        actions={<Button onClick={() => setAdding(true)}><Plus className="h-4 w-4" aria-hidden /> New cycle</Button>} />
      <CompanyNote />
      <Card>
        <DataTable columns={columns} rows={data} rowKey={(c) => String(c.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
          onRowClick={(c) => router.push(`/app/performance/cycles/${c.id}`)}
          empty={<EmptyState title="No review cycles" description="Open one to start reviews." />} />
      </Card>
      <CycleFormModal open={adding} onOpenChange={setAdding} onSaved={(d) => router.push(`/app/performance/cycles/${d.cycle.id}`)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PerformanceManage}><Cycles /></RequirePermission>;
}
