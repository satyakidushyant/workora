import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { Cycle, CycleDetail, CycleInput, Goal, GoalInput, GoalQuery, Page, Review, ReviewQuery, ReviewStep } from '../types';

const base = '/api/v1/performance';
const silent = { silent: true };

/** Review cycles, reviews and goals of the active company. */
export const performanceService = {
  cycles: async () => unwrap(await api.get<ApiResponse<Cycle[]>>(`${base}/cycles`)),
  cycle: async (id: number) => unwrap(await api.get<ApiResponse<CycleDetail>>(`${base}/cycles/${id}`)),
  createCycle: async (v: CycleInput) => unwrap(await api.post<ApiResponse<CycleDetail>>(`${base}/cycles`, v, silent)),
  updateCycle: async (id: number, v: CycleInput) => unwrap(await api.put<ApiResponse<CycleDetail>>(`${base}/cycles/${id}`, v, silent)),
  /** Returns the server's message too ("3 employees added to the cycle."). */
  addParticipants: async (id: number, v: { everyone: boolean; employeeIds?: number[] }) => {
    const res = await api.post<ApiResponse<CycleDetail>>(`${base}/cycles/${id}/participants`, { employeeIds: [], ...v }, silent);
    return { detail: unwrap(res), message: res.data.message };
  },
  closeCycle: async (id: number) => unwrap(await api.post<ApiResponse<CycleDetail>>(`${base}/cycles/${id}/close`, null, silent)),

  reviews: async (q: ReviewQuery) => unwrap(await api.get<ApiResponse<Page<Review>>>(`${base}/appraisals`, { params: q })),
  myReviews: async () => unwrap(await api.get<ApiResponse<Review[]>>(`${base}/appraisals/me`)),
  review: async (id: number) => unwrap(await api.get<ApiResponse<Review>>(`${base}/appraisals/${id}`)),
  rate: async (id: number, step: ReviewStep, v: { rating: number; comments?: string }) =>
    unwrap(await api.post<ApiResponse<Review>>(`${base}/appraisals/${id}/${step}`, { rating: v.rating, comments: v.comments || null }, silent)),
  move: async (id: number, move: 'skip-self-review' | 'return-to-manager') =>
    unwrap(await api.post<ApiResponse<Review>>(`${base}/appraisals/${id}/${move}`, null, silent)),
  changeReviewer: async (id: number, reviewerEmployeeId: number | null) =>
    unwrap(await api.put<ApiResponse<Review>>(`${base}/appraisals/${id}/reviewer`, { reviewerEmployeeId }, silent)),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/appraisals/${id}`, silent)),

  myGoals: async () => unwrap(await api.get<ApiResponse<Goal[]>>(`${base}/goals/me`)),
  goals: async (q: GoalQuery) => unwrap(await api.get<ApiResponse<Page<Goal>>>(`${base}/goals`, { params: q })),
  createGoal: async (v: GoalInput) =>
    unwrap(await api.post<ApiResponse<Goal>>(`${base}/goals`, { ...v, description: v.description || null, employeeId: v.employeeId ?? null }, silent)),
  updateGoal: async (id: number, v: GoalInput) =>
    unwrap(await api.put<ApiResponse<Goal>>(`${base}/goals/${id}`, { ...v, description: v.description || null }, silent)),
  progress: async (id: number, v: { progress: number; note?: string }) =>
    unwrap(await api.post<ApiResponse<Goal>>(`${base}/goals/${id}/progress`, { progress: v.progress, note: v.note || null }, silent)),
  cancelGoal: async (id: number) => unwrap(await api.post<ApiResponse<Goal>>(`${base}/goals/${id}/cancel`, null, silent)),
};
