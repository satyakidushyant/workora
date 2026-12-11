'use client';

import { CalendarRange, Plus } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { GoalFormModal } from '@/features/performance/components/goal-modals';
import { GoalList } from '@/features/performance/components/goal-list';
import { RatingDisplay, ReviewStatusBadge } from '@/features/performance/components/review-bits';
import { useCycles, useGoals, useReviews } from '@/features/performance/hooks/usePerformance';
import { GoalStatus, ReviewStatus, reviewStatusOrder, type GoalStatusCode, type Review, type ReviewStatusCode } from '@/features/performance/types';

const PAGE_SIZE = 20;
type Tab = 'reviews' | 'goals';

function Reviews({ isHr }: { isHr: boolean }) {
  const router = useRouter();
  const [cycleId, setCycleId] = useState('');
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data: cycles } = useCycles(isHr);
  const { data, error, isLoading, mutate } = useReviews({
    pageNumber: page, pageSize: PAGE_SIZE, cycleId: cycleId ? Number(cycleId) : undefined,
    status: status ? (Number(status) as ReviewStatusCode) : undefined, searchTerm: searchTerm || undefined,
  });

  const columns: Column<Review>[] = [
    { key: 'emp', header: 'Employee', cell: (r) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{r.employeeName}</span><span className="block text-xs text-slate-500">{r.employeeCode}</span></span>
    ) },
    { key: 'cycle', header: 'Cycle', cell: (r) => (
      <span><span className="text-slate-900 dark:text-slate-100">{r.cycleName}</span><span className="block text-xs text-slate-500">due {formatDate(r.dueDate)}</span></span>
    ) },
    ...(isHr ? [{ key: 'rev', header: 'Reviewer', cell: (r: Review) => r.reviewerName ?? <span className="text-slate-500">HR</span> }] : []),
    { key: 'status', header: 'Status', cell: (r) => <ReviewStatusBadge status={r.status} /> },
    { key: 'final', header: 'Final rating', cell: (r) => <RatingDisplay rating={r.finalRating} /> },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        {isHr && (
          <Field label="Cycle" htmlFor="pr-cycle">
            <Select id="pr-cycle" className="w-48" value={cycleId} onChange={(e) => { setCycleId(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {(cycles ?? []).map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </Select>
          </Field>
        )}
        <Field label="Status" htmlFor="pr-status">
          <Select id="pr-status" className="w-44" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
            <option value="">All</option>
            {reviewStatusOrder.map((s) => <option key={s} value={s}>{ReviewStatus[s]}</option>)}
          </Select>
        </Field>
        <Field label="Search" htmlFor="pr-search">
          <Input id="pr-search" className="w-64" placeholder="Employee name or code" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        </Field>
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(r) => String(r.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        rowClassName={(r) => (r.actions.managerReview || r.actions.finalize ? 'bg-amber-50/60 dark:bg-amber-950/20' : undefined)}
        onRowClick={(r) => router.push(`/app/performance/reviews/${r.id}`)}
        empty={<EmptyState title="No reviews" description={isHr ? 'Open a review cycle and add people to it.' : 'Reviews of the people who report to you show up here.'} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

function Goals() {
  const [status, setStatus] = useState('1');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [adding, setAdding] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useGoals({
    pageNumber: page, pageSize: PAGE_SIZE, status: status ? (Number(status) as GoalStatusCode) : undefined, searchTerm: searchTerm || undefined,
  });

  return (
    <Card>
      <div className="flex flex-wrap items-end justify-between gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <div className="flex flex-wrap items-end gap-3">
          <Field label="Status" htmlFor="pg-status">
            <Select id="pg-status" className="w-40" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(GoalStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="pg-search">
            <Input id="pg-search" className="w-64" placeholder="Goal or employee" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <Button variant="secondary" onClick={() => setAdding(true)}><Plus className="h-4 w-4" aria-hidden /> Set a goal</Button>
      </div>
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : isLoading || !data ? <Skeleton className="m-4 h-32" /> : (
        <>
          <GoalList goals={data.items} showEmployee empty="Goals of the people who report to you show up here." />
          <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />
        </>
      )}
      <GoalFormModal open={adding} onOpenChange={setAdding} chooseEmployee />
    </Card>
  );
}

function Performance() {
  const isHr = useHasPermission(Permissions.PerformanceManage);
  const [tab, setTab] = useState<Tab>('reviews');
  return (
    <>
      <PageHeader title="Performance" description={isHr ? 'Reviews and goals across the company.' : 'Reviews and goals of the people who report to you.'}
        actions={isHr && <Button asChild variant="secondary"><Link href="/app/performance/cycles"><CalendarRange className="h-4 w-4" aria-hidden /> Review cycles</Link></Button>} />
      <CompanyNote />
      <div role="tablist" aria-label="Show" className="mb-4 inline-flex rounded-lg border border-slate-200 p-0.5 dark:border-slate-800">
        {([['reviews', 'Reviews'], ['goals', 'Goals']] as const).map(([v, label]) => (
          <button key={v} type="button" role="tab" aria-selected={tab === v} onClick={() => setTab(v)}
            className={cn('rounded-full px-3 py-1.5 text-sm', tab === v ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
            {label}
          </button>
        ))}
      </div>
      {tab === 'reviews' ? <Reviews isHr={isHr} /> : <Goals />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PerformanceView}><Performance /></RequirePermission>;
}
