'use client';

import { ListChecks, Play } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { OnboardingProgress, OnboardingStatusBadge } from '@/features/onboarding/components/badges';
import { StartOnboardingModal } from '@/features/onboarding/components/start-onboarding-modal';
import { dueLabel, todayIst } from '@/features/onboarding/format';
import { useOnboardings } from '@/features/onboarding/hooks/useOnboarding';
import { OnboardingStatus, type Onboarding, type OnboardingStatusCode } from '@/features/onboarding/types';

const PAGE_SIZE = 20;
type Tile = 'progress' | 'overdue';

function Onboardings() {
  const router = useRouter();
  const canManage = useHasPermission(Permissions.OnboardingManage);
  const [tile, setTile] = useState<Tile | ''>('progress');
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [starting, setStarting] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const today = todayIst();
  const { data, error, isLoading, mutate } = useOnboardings({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as OnboardingStatusCode) : tile ? 1 : undefined,
    overdueOnly: tile === 'overdue' || undefined,
    searchTerm: searchTerm || undefined,
  });
  const counts = data?.counts;
  const tiles: { key: Tile | null; label: string; value: number | undefined; alert?: boolean }[] = [
    { key: 'progress', label: 'In progress', value: counts?.inProgress },
    { key: 'overdue', label: 'With late items', value: counts?.overdue, alert: !!counts?.overdue },
    { key: null, label: 'Documents to check', value: counts?.documentsToCheck, alert: !!counts?.documentsToCheck },
    { key: null, label: 'Completed this month', value: counts?.completedThisMonth },
  ];
  const pickTile = (t: Tile) => { setTile(tile === t ? '' : t); setStatus(''); setPage(1); };

  const columns: Column<Onboarding>[] = [
    { key: 'who', header: 'New joiner', cell: (o) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{o.employeeName}</span>
        <span className="block text-xs text-slate-500">{o.employeeCode}{o.designationTitle ? ` · ${o.designationTitle}` : ''}{o.departmentName ? ` · ${o.departmentName}` : ''}</span></span>
    ) },
    { key: 'start', header: 'Joining', cell: (o) => <span className="whitespace-nowrap">{formatDate(o.startDate)}</span> },
    { key: 'progress', header: 'Progress', cell: (o) => <OnboardingProgress done={o.done} total={o.total} className="w-40" /> },
    { key: 'next', header: 'Next due', cell: (o) => o.status !== 1 ? <span className="text-slate-400">—</span> : (
      <span className="text-sm">
        {o.overdue > 0 ? <span className="font-medium text-red-600 dark:text-red-400">{o.overdue} late</span>
          : o.nextDueDate ? <span className="text-slate-600 dark:text-slate-300">{dueLabel(o.nextDueDate, today)}</span> : <span className="text-slate-400">—</span>}
        {o.toCheck > 0 && <span className="block text-xs text-amber-700 dark:text-amber-400">{o.toCheck} to check</span>}
      </span>
    ) },
    { key: 'status', header: 'Status', cell: (o) => <OnboardingStatusBadge status={o.status} /> },
  ];

  return (
    <>
      <PageHeader title="Onboarding" description="New joiners and what is left before they are fully set up."
        actions={<div className="flex flex-wrap gap-2">
          <Button variant="secondary" asChild><Link href="/app/onboarding/checklist"><ListChecks className="h-4 w-4" aria-hidden /> Checklist</Link></Button>
          {canManage && <Button onClick={() => setStarting(true)}><Play className="h-4 w-4" aria-hidden /> Start onboarding</Button>}
        </div>} />
      <CompanyNote />
      <div className="mb-6 grid grid-cols-2 gap-3 lg:grid-cols-4">
        {tiles.map((t) => {
          const active = t.key !== null && tile === t.key;
          const body = <>
            <span className="block text-sm text-slate-500">{t.label}</span>
            <span className={cn('mt-1 block text-2xl font-semibold tabular-nums', t.alert ? 'text-amber-600 dark:text-amber-400' : 'text-slate-900 dark:text-slate-100')}>{t.value ?? '—'}</span>
          </>;
          return t.key === null
            ? <div key={t.label} className="rounded-lg border border-slate-200 bg-white p-4 dark:border-slate-800 dark:bg-slate-900">{body}</div>
            : (
              <button key={t.label} type="button" aria-pressed={active} onClick={() => pickTile(t.key as Tile)}
                className={cn('rounded-lg border bg-white p-4 text-left transition-colors dark:bg-slate-900',
                  active ? 'border-brand-500 ring-1 ring-brand-500' : 'border-slate-200 hover:border-slate-300 dark:border-slate-800')}>
                {body}
              </button>
            );
        })}
      </div>
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="ob-status">
            <Select id="ob-status" className="w-44" value={status}
              onChange={(e) => { setStatus(e.target.value); setTile(''); setPage(1); }}>
              <option value="">{tile ? 'In progress' : 'All'}</option>
              {Object.entries(OnboardingStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="ob-search">
            <Input id="ob-search" className="w-64" placeholder="Name or employee code" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(o) => String(o.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(o) => router.push(`/app/onboarding/${o.id}`)}
          empty={<EmptyState title="No onboardings" description={tile === 'overdue' ? 'Nothing is late.' : canManage ? 'Start one for a new joiner.' : 'Nothing matches these filters.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      {canManage && <StartOnboardingModal open={starting} onOpenChange={setStarting} />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.OnboardingView}><Onboardings /></RequirePermission>;
}
