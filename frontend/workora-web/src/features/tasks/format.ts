import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { Task, TaskPriorityCode, TaskStatusCode } from './types';

export function statusTone(status: TaskStatusCode): BadgeTone {
  return status === 1 ? 'neutral' : status === 2 ? 'info' : status === 3 ? 'warning' : status === 4 ? 'success' : 'neutral';
}

export function priorityTone(priority: TaskPriorityCode): BadgeTone {
  return priority === 4 ? 'danger' : priority === 3 ? 'warning' : 'neutral';
}

function days(from: string, to: string): number {
  return Math.round((Date.parse(to) - Date.parse(from)) / 86_400_000);
}

/** "Due today", "Due tomorrow", "Due in 3 days", "1 day late", "4 days late"; null once the task is closed. */
export function dueText(task: Pick<Task, 'dueDate' | 'status'>, today: string): string | null {
  if (task.status === 4 || task.status === 5) return null;
  const d = days(today, task.dueDate);
  if (d === 0) return 'Due today';
  if (d === 1) return 'Due tomorrow';
  if (d > 1) return `Due in ${d} days`;
  return d === -1 ? '1 day late' : `${-d} days late`;
}

/** The board columns of My tasks; cancelled tasks are left off. */
export const boardColumns: { status: TaskStatusCode; title: string }[] = [
  { status: 1, title: 'To do' },
  { status: 2, title: 'In progress' },
  { status: 3, title: 'In review' },
  { status: 4, title: 'Done' },
];

/** Open first by due date, then the rest newest first. */
export function sortTasks(tasks: Task[]): Task[] {
  return [...tasks].sort((a, b) =>
    a.status === 4 && b.status === 4
      ? (b.completedAt ?? '').localeCompare(a.completedAt ?? '')
      : a.dueDate.localeCompare(b.dueDate) || b.priority - a.priority);
}
