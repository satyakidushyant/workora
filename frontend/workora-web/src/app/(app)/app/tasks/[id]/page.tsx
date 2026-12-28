'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
import { use } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { TaskActionButtons } from '@/features/tasks/components/task-actions';
import { TaskDue, TaskPriorityBadge, TaskStatusBadge } from '@/features/tasks/components/task-badges';
import { TaskComments } from '@/features/tasks/components/task-comments';
import { useTask } from '@/features/tasks/hooks/useTasks';
import { localToday } from '@/lib/dates';

function TaskPage({ id }: { id: string }) {
  const { data, error, isLoading, mutate } = useTask(id);
  const fromMine = useSearchParams().get('from') === 'my';
  const canTeam = useHasPermission(Permissions.TasksCreate);
  const today = localToday();
  const toTeam = canTeam && !fromMine;

  const back = (
    <Link href={toTeam ? '/app/tasks' : '/app/my/tasks'} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
      <ArrowLeft className="h-4 w-4" /> {toTeam ? 'Tasks' : 'My tasks'}
    </Link>
  );
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const t = data.task;
  const waiting = t.status === 3 && !t.actions.complete && !t.isSelfTask ? `Waiting for ${t.createdByName} to review it.` : null;

  return (
    <>
      {back}
      <PageHeader
        title={t.title}
        description={<span className="flex flex-wrap items-center gap-2"><TaskStatusBadge status={t.status} /><TaskPriorityBadge priority={t.priority} /><TaskDue task={t} today={today} className="text-sm" /></span>}
        actions={<TaskActionButtons task={t} />}
      />
      {waiting && <p className="-mt-2 mb-4 text-sm text-slate-500">{waiting}</p>}

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="Comments and activity" />
          <CardBody>
            {t.description && <p className="mb-6 whitespace-pre-line rounded-lg bg-slate-50 p-3 text-sm text-slate-800 dark:bg-slate-800/60 dark:text-slate-200">{t.description}</p>}
            <TaskComments taskId={t.id} comments={data.comments} canComment={t.actions.comment} />
          </CardBody>
        </Card>
        <Card className="self-start">
          <CardHeader title="Details" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Who does it', value: <span>{t.assigneeName}<span className="block text-xs text-slate-500">{t.assigneeCode}</span></span> },
              { label: 'Given by', value: t.isSelfTask ? 'Own task' : t.createdByName },
              { label: 'Due', value: formatDate(t.dueDate) },
              { label: 'Added', value: formatDate(t.createdAt) },
              ...(t.completedAt ? [{ label: 'Done', value: formatDate(t.completedAt) }] : []),
            ]} />
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const canTeam = useHasPermission(Permissions.TasksCreate);
  if (!isUuid(id)) return <LinkOutOfDate listHref={canTeam ? '/app/tasks' : '/app/my/tasks'} listLabel={canTeam ? 'Tasks' : 'My tasks'} />;
  return <RequirePermission permission={Permissions.TasksView}><TaskPage id={id} /></RequirePermission>;
}
