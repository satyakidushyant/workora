import { Badge } from '@workora/shared/components/ui/badge';
import { cn } from '@workora/shared/lib/utils';
import { dueText, priorityTone, statusTone } from '../format';
import { TaskPriority, TaskStatus, type Task, type TaskPriorityCode, type TaskStatusCode } from '../types';

export function TaskStatusBadge({ status }: { status: TaskStatusCode }) {
  return <Badge tone={statusTone(status)}>{TaskStatus[status]}</Badge>;
}

export function TaskPriorityBadge({ priority }: { priority: TaskPriorityCode }) {
  return <Badge tone={priorityTone(priority)}>{TaskPriority[priority]}</Badge>;
}

/** Due date with "late" in red for overdue tasks. */
export function TaskDue({ task, today, className }: { task: Task; today: string; className?: string }) {
  const text = dueText(task, today);
  return (
    <span className={cn('tabular-nums', task.isOverdue ? 'font-medium text-red-600 dark:text-red-400' : 'text-slate-500', className)}>
      {text ?? `Due ${new Date(task.dueDate).toLocaleDateString('en-GB', { day: '2-digit', month: 'short' })}`}
    </span>
  );
}
