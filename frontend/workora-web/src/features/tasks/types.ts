export const TaskStatus = { 1: 'To do', 2: 'In progress', 3: 'In review', 4: 'Done', 5: 'Cancelled' } as const;
export type TaskStatusCode = 1 | 2 | 3 | 4 | 5;

export const TaskPriority = { 1: 'Low', 2: 'Medium', 3: 'High', 4: 'Urgent' } as const;
export type TaskPriorityCode = 1 | 2 | 3 | 4;

/** What the signed-in user may do with a task now (worked out by the server). */
export interface TaskActions {
  start: boolean;
  pause: boolean;
  submit: boolean;
  complete: boolean;
  sendBack: boolean;
  reopen: boolean;
  cancel: boolean;
  edit: boolean;
  comment: boolean;
}

export interface Task {
  id: number;
  title: string;
  description: string | null;
  priority: TaskPriorityCode;
  status: TaskStatusCode;
  dueDate: string;
  isOverdue: boolean;
  assigneeId: number;
  assigneeCode: string;
  assigneeName: string;
  createdByEmployeeId: number | null;
  createdByName: string;
  isSelfTask: boolean;
  createdAt: string;
  completedAt: string | null;
  actions: TaskActions;
}

export interface TaskComment {
  id: number;
  /** 1 comment, 2 activity line. */
  kind: 1 | 2;
  authorName: string;
  body: string;
  createdAt: string;
  isMine: boolean;
}

export interface TaskDetail {
  task: Task;
  comments: TaskComment[];
}

export interface TaskCounts {
  open: number;
  inReview: number;
  overdue: number;
}

export interface TaskPage {
  items: Task[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  counts: TaskCounts;
}

export interface TaskQuery {
  pageNumber: number;
  pageSize: number;
  status?: TaskStatusCode;
  openOnly?: boolean;
  overdueOnly?: boolean;
  priority?: TaskPriorityCode;
  assigneeId?: number;
  searchTerm?: string;
}

export interface TaskInput {
  title: string;
  description?: string | null;
  priority: TaskPriorityCode;
  dueDate: string;
  assigneeId?: number | null;
}

export type TaskMove = 'start' | 'pause' | 'submit' | 'complete' | 'send-back' | 'reopen' | 'cancel';
