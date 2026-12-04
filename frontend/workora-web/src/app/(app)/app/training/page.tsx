'use client';

import { Plus } from 'lucide-react';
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
import { todayIst } from '@/features/onboarding/format';
import { ProgramStatusBadge } from '@/features/training/components/badges';
import { ProgramModal } from '@/features/training/components/program-modal';
import { seatsLabel, whenLabel } from '@/features/training/format';
import { useTrainingPrograms } from '@/features/training/hooks/useTraining';
import {
  TrainingCategory, TrainingMode, TrainingProgramStatus, type TrainingCategoryCode, type TrainingProgram, type TrainingProgramStatusCode,
} from '@/features/training/types';

const PAGE_SIZE = 20;
/** '' is current and upcoming (the default), 'all' is everything, else a status code. */
type View = '' | 'all' | `${TrainingProgramStatusCode}`;

function Programs() {
  const router = useRouter();
  const canManage = useHasPermission(Permissions.TrainingManage);
  const [view, setView] = useState<View>('');
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [creating, setCreating] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const today = todayIst();
  const { data, error, isLoading, mutate } = useTrainingPrograms({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: view && view !== 'all' ? (Number(view) as TrainingProgramStatusCode) : undefined,
    category: category ? (Number(category) as TrainingCategoryCode) : undefined,
    upcomingOnly: view === '' || undefined,
    searchTerm: searchTerm || undefined,
  });
  const counts = data?.counts;
  const tiles: { view: View | null; label: string; value: number | undefined }[] = [
    { view: null, label: 'Not started yet', value: counts?.upcoming },
    { view: null, label: 'Running today', value: counts?.running },
    ...(canManage ? [{ view: '1' as const, label: 'Drafts', value: counts?.drafts }] : []),
    { view: null, label: 'Held this year', value: counts?.completedThisYear },
  ];
  const pick = (v: View) => { setView(v); setPage(1); };

  const columns: Column<TrainingProgram>[] = [
    { key: 'title', header: 'Program', cell: (p) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{p.title}</span>
        <span className="block text-xs text-slate-500">{TrainingCategory[p.category]} · {TrainingMode[p.mode]} · {p.trainerName}</span></span>
    ) },
    { key: 'when', header: 'When', cell: (p) => (
      <span className="whitespace-nowrap text-sm">{formatDate(p.startDate)}{p.endDate !== p.startDate && <> – {formatDate(p.endDate)}</>}
        {p.status === 2 && <span className="block text-xs text-slate-500">{whenLabel(p, today)}</span>}</span>
    ) },
    { key: 'seats', header: 'People', cell: (p) => (
      <span className="text-sm">{seatsLabel(p)}{p.status === 3 && <span className="block text-xs text-slate-500">{p.completed} completed</span>}
        {p.status === 2 && p.seatsLeft === 0 && <span className="block text-xs text-amber-700 dark:text-amber-400">Full</span>}</span>
    ) },
    { key: 'status', header: 'Status', cell: (p) => <ProgramStatusBadge status={p.status} /> },
  ];

  return (
    <>
      <PageHeader title="Training" description="Programs for your people: who is going, who completed them and how they rated them."
        actions={canManage && <Button onClick={() => setCreating(true)}><Plus className="h-4 w-4" aria-hidden /> New program</Button>} />
      <CompanyNote />
      <div className={cn('mb-6 grid grid-cols-2 gap-3', tiles.length === 4 ? 'lg:grid-cols-4' : 'lg:grid-cols-3')}>
        {tiles.map((t) => {
          const active = t.view !== null && view === t.view;
          const body = <>
            <span className="block text-sm text-slate-500">{t.label}</span>
            <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{t.value ?? '—'}</span>
          </>;
          return t.view === null
            ? <div key={t.label} className="rounded-lg border border-slate-200 bg-white p-4 dark:border-slate-800 dark:bg-slate-900">{body}</div>
            : (
              <button key={t.label} type="button" aria-pressed={active} onClick={() => pick(active ? '' : (t.view as View))}
                className={cn('rounded-lg border bg-white p-4 text-left transition-colors dark:bg-slate-900',
                  active ? 'border-brand-500 ring-1 ring-brand-500' : 'border-slate-200 hover:border-slate-300 dark:border-slate-800')}>
                {body}
              </button>
            );
        })}
      </div>
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Show" htmlFor="tr-status">
            <Select id="tr-status" className="w-52" value={view} onChange={(e) => pick(e.target.value as View)}>
              <option value="">Current and upcoming</option>
              <option value="all">All</option>
              {Object.entries(TrainingProgramStatus).filter(([v]) => canManage || v !== '1').map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Category" htmlFor="tr-cat">
            <Select id="tr-cat" className="w-44" value={category} onChange={(e) => { setCategory(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(TrainingCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="tr-search">
            <Input id="tr-search" className="w-64" placeholder="Program or trainer" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(p) => String(p.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(p) => router.push(`/app/training/${p.id}`)}
          empty={<EmptyState title="No programs" description={view === '' ? 'Nothing is running or coming up.' : canManage ? 'Create one to get started.' : 'Nothing matches these filters.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      {canManage && <ProgramModal program={null} open={creating} onOpenChange={setCreating} />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.TrainingView}><Programs /></RequirePermission>;
}
