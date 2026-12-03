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
import { TaskDue, TaskPriorityBadge, TaskStatusBadge } from '@/features/tasks/components/task-badges';
import { TaskFormModal } from '@/features/tasks/components/task-form-modal';
import { useTeamTasks } from '@/features/tasks/hooks/useTasks';
import { TaskPriority, TaskStatus, type Task, type TaskPriorityCode, type TaskStatusCode } from '@/features/tasks/types';
import { localToday } from '@/lib/dates';

const PAGE_SIZE = 20;
type Tile = 'open' | 'review' | 'overdue';

function TeamTasks() {
  const router = useRouter();
  const isHr = useHasPermission(Permissions.TasksManage);
  const today = localToday();
  const [tile, setTile] = useState<Tile | ''>('open');
  const [status, setStatus] = useState('');
  const [priority, setPriority] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [adding, setAdding] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const statusCode = tile === 'review' ? 3 : status ? (Number(status) as TaskStatusCode) : undefined;
  const { data, error, isLoading, mutate } = useTeamTasks({
    pageNumber: page, pageSize: PAGE_SIZE, status: statusCode,
    openOnly: tile === 'open' || undefined, overdueOnly: tile === 'overdue' || undefined,
    priority: priority ? (Number(priority) as TaskPriorityCode) : undefined, searchTerm: searchTerm || undefined,
  });
  const counts = data?.counts;
  const tiles: { key: Tile; label: string; value: number | undefined; alert?: boolean }[] = [
    { key: 'open', label: 'Open', value: counts?.open },
    { key: 'review', label: 'Waiting for review', value: counts?.inReview },
    { key: 'overdue', label: 'Overdue', value: counts?.overdue, alert: !!counts?.overdue },
  ];
  const pickTile = (t: Tile) => { setTile(tile === t ? '' : t); setStatus(''); setPage(1); };

  const columns: Column<Task>[] = [
    { key: 'title', header: 'Task', cell: (t) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{t.title}</span>
        <span className="block text-xs text-slate-500">{t.isSelfTask ? 'Own task' : `From ${t.createdByName}`}</span></span>
    ) },
    { key: 'who', header: 'Who', cell: (t) => (
      <span><span className="text-slate-900 dark:text-slate-100">{t.assigneeName}</span><span className="block text-xs text-slate-500">{t.assigneeCode}</span></span>
    ) },
    { key: 'due', header: 'Due', cell: (t) => (
      <span><span className="block tabular-nums">{formatDate(t.dueDate)}</span><TaskDue task={t} today={today} className="text-xs" /></span>
    ) },
    { key: 'prio', header: 'Priority', cell: (t) => <TaskPriorityBadge priority={t.priority} /> },
    { key: 'status', header: 'Status', cell: (t) => <TaskStatusBadge status={t.status} /> },
  ];

  return (
    <>
      <PageHeader title="Tasks" description={isHr ? 'Work given to people across the company.' : 'Work given to the people who report to you.'}
        actions={<Button onClick={() => setAdding(true)}><Plus className="h-4 w-4" aria-hidden /> New task</Button>} />
      <CompanyNote />
      <div className="mb-6 grid grid-cols-3 gap-3">
        {tiles.map((t) => {
          const active = tile === t.key;
          return (
            <button key={t.key} type="button" aria-pressed={active} onClick={() => pickTile(t.key)}
              className={cn('rounded-lg border bg-white p-4 text-left transition-colors dark:bg-slate-900',
                active ? 'border-brand-500 ring-1 ring-brand-500' : 'border-slate-200 hover:border-slate-300 dark:border-slate-800')}>
              <span className="block text-sm text-slate-500">{t.label}</span>
              <span className={cn('mt-1 block text-2xl font-semibold tabular-nums', t.alert ? 'text-red-600 dark:text-red-400' : 'text-slate-900 dark:text-slate-100')}>{t.value ?? '—'}</span>
            </button>
          );
        })}
      </div>
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="tk-status">
            <Select id="tk-status" className="w-40" value={tile === 'review' ? '3' : status} disabled={tile === 'review'}
              onChange={(e) => { setStatus(e.target.value); if (tile === 'open' && e.target.value) setTile(''); setPage(1); }}>
              <option value="">{tile === 'open' ? 'Open' : 'All'}</option>
              {Object.entries(TaskStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Priority" htmlFor="tk-prio">
            <Select id="tk-prio" className="w-36" value={priority} onChange={(e) => { setPriority(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(TaskPriority).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="tk-search">
            <Input id="tk-search" className="w-64" placeholder="Title or employee" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(t) => String(t.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          rowClassName={(t) => (t.isOverdue ? 'bg-red-50/60 dark:bg-red-950/30' : undefined)}
          onRowClick={(t) => router.push(`/app/tasks/${t.id}`)}
          empty={<EmptyState title="No tasks" description={tile === 'overdue' ? 'Nothing is late.' : 'Give someone a task to see it here.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <TaskFormModal open={adding} onOpenChange={setAdding} onSaved={(d) => router.push(`/app/tasks/${d.task.id}`)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.TasksCreate}><TeamTasks /></RequirePermission>;
}
