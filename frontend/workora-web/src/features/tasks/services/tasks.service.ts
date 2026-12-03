import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { Task, TaskDetail, TaskInput, TaskMove, TaskPage, TaskQuery } from '../types';

const base = '/api/v1/tasks';
const silent = { silent: true };
const clean = (v: TaskInput) => ({ ...v, description: v.description || null, assigneeId: v.assigneeId ?? null });

/** Tasks of the active company. */
export const tasksService = {
  list: async (q: TaskQuery) => unwrap(await api.get<ApiResponse<TaskPage>>(base, { params: q })),
  mine: async (view: 'assigned' | 'created') =>
    unwrap(await api.get<ApiResponse<Task[]>>(`${base}/me`, { params: { view: view === 'created' ? 2 : 1 } })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<TaskDetail>>(`${base}/${id}`)),
  create: async (v: TaskInput) => unwrap(await api.post<ApiResponse<TaskDetail>>(base, clean(v), silent)),
  update: async (id: number, v: TaskInput) => unwrap(await api.put<ApiResponse<TaskDetail>>(`${base}/${id}`, clean(v), silent)),
  move: async (id: number, move: TaskMove, comment?: string) =>
    unwrap(await api.post<ApiResponse<TaskDetail>>(`${base}/${id}/${move}`, { comment: comment || null }, silent)),
  comment: async (id: number, body: string) =>
    unwrap(await api.post<ApiResponse<TaskDetail>>(`${base}/${id}/comments`, { body }, silent)),
};
