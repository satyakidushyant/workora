'use client';

import { Plus } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn } from '@workora/shared/lib/utils';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { TaskDue, TaskPriorityBadge } from '@/features/tasks/components/task-badges';
import { TaskFormModal } from '@/features/tasks/components/task-form-modal';
import { boardColumns, sortTasks } from '@/features/tasks/format';
import { useMyTasks } from '@/features/tasks/hooks/useTasks';
import type { Task } from '@/features/tasks/types';
import { localToday } from '@/lib/dates';

type View = 'assigned' | 'created';

function TaskCard({ task, today, view }: { task: Task; today: string; view: View }) {
  return (
    <Link href={`/app/tasks/${task.id}?from=my`}
      className={cn('block rounded-lg border bg-white p-3 text-sm shadow-sm transition-colors hover:border-brand-400 dark:bg-slate-900',
        task.isOverdue ? 'border-red-300 dark:border-red-900' : 'border-slate-200 dark:border-slate-800')}>
      <p className="font-medium text-slate-900 dark:text-slate-100">{task.title}</p>
      <p className="mt-0.5 text-xs text-slate-500">
        {view === 'created' ? `For ${task.assigneeName}` : task.isSelfTask ? 'Own task' : `From ${task.createdByName}`}
      </p>
      <div className="mt-2 flex items-center justify-between gap-2">
        <TaskDue task={task} today={today} className="text-xs" />
        {task.priority >= 3 && <TaskPriorityBadge priority={task.priority} />}
      </div>
    </Link>
  );
}

function MyTasks() {
  const canTeam = useHasPermission(Permissions.TasksCreate);
  const [view, setView] = useState<View>('assigned');
  const [adding, setAdding] = useState(false);
  const { data, error, isLoading, mutate } = useMyTasks(view);
  const today = localToday();
  const tasks = sortTasks(data ?? []);
  const cancelled = tasks.filter((t) => t.status === 5).length;

  return (
    <>
      <PageHeader title="My tasks"
        description={view === 'assigned' ? 'Work given to you, and tasks you set yourself.' : 'Tasks you gave to other people.'}
        actions={<Button onClick={() => setAdding(true)}><Plus className="h-4 w-4" aria-hidden /> Add a task</Button>} />
      {canTeam && (
        <div role="tablist" aria-label="Which tasks" className="mb-4 inline-flex rounded-lg border border-slate-200 p-0.5 dark:border-slate-800">
          {([['assigned', 'Assigned to me'], ['created', 'Assigned by me']] as const).map(([v, label]) => (
            <button key={v} type="button" role="tab" aria-selected={view === v} onClick={() => setView(v)}
              className={cn('rounded-full px-3 py-1.5 text-sm', view === v ? 'bg-brand-600 text-white on-brand' : 'text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800')}>
              {label}
            </button>
          ))}
        </div>
      )}
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : isLoading || !data ? <Skeleton className="h-64" /> : (
        <>
          <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
            {boardColumns.map((c) => {
              const items = tasks.filter((t) => t.status === c.status);
              return (
                <section key={c.status} aria-label={c.title} className="rounded-lg bg-slate-50 p-3 dark:bg-slate-900/50">
                  <h2 className="mb-3 flex items-center justify-between text-sm font-medium text-slate-700 dark:text-slate-300">
                    {c.title}<span className="tabular-nums text-slate-400">{items.length}</span>
                  </h2>
                  <div className="space-y-2">
                    {items.length === 0
                      ? <p className="py-4 text-center text-xs text-slate-400">Nothing here</p>
                      : items.map((t) => <TaskCard key={t.id} task={t} today={today} view={view} />)}
                  </div>
                </section>
              );
            })}
          </div>
          {cancelled > 0 && <p className="mt-4 text-sm text-slate-500">{cancelled} cancelled task{cancelled === 1 ? '' : 's'} not shown.</p>}
        </>
      )}
      <TaskFormModal open={adding} onOpenChange={setAdding} forSelf={view === 'assigned' || !canTeam} />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Tasks}>
      <RequirePermission permission={Permissions.TasksView}>
        {linked ? <MyTasks /> : <><PageHeader title="My tasks" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
