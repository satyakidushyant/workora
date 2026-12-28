import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type {
  MyTraining, TrainingNominee, TrainingProgramDetail, TrainingProgramInput, TrainingProgramPage, TrainingProgramQuery, TrainingRecord,
} from '../types';

const base = '/api/v1/training';
const silent = { silent: true };

/** Training programs of the active company, enrolments and each employee's training. */
export const trainingService = {
  list: async (q: TrainingProgramQuery) => unwrap(await api.get<ApiResponse<TrainingProgramPage>>(`${base}/programs`, { params: q })),
  get: async (id: string) => unwrap(await api.get<ApiResponse<TrainingProgramDetail>>(`${base}/programs/${id}`)),
  create: async (v: TrainingProgramInput) => unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/programs`, v, silent)),
  update: async (id: string, v: TrainingProgramInput) => unwrap(await api.put<ApiResponse<TrainingProgramDetail>>(`${base}/programs/${id}`, v, silent)),
  publish: async (id: string) => unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/programs/${id}/publish`, null, silent)),
  complete: async (id: string) => unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/programs/${id}/complete`, null, silent)),
  cancel: async (id: string, reason: string) =>
    unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/programs/${id}/cancel`, { reason }, silent)),

  nominees: async (id: string, search?: string) =>
    unwrap(await api.get<ApiResponse<TrainingNominee[]>>(`${base}/programs/${id}/nominees`, { params: { search: search || undefined }, ...silent })),
  nominate: async (id: string, employeeIds: string[], departmentId: string | null) =>
    unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/programs/${id}/nominate`, { employeeIds, departmentId }, silent)),
  enrol: async (id: string) => unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/programs/${id}/enrol`, null, silent)),
  withdraw: async (enrollmentId: string) =>
    unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/enrollments/${enrollmentId}/withdraw`, null, silent)),
  recordOutcome: async (enrollmentId: string, completed: boolean, score: number | null) =>
    unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/enrollments/${enrollmentId}/outcome`, { completed, score }, silent)),
  giveFeedback: async (enrollmentId: string, rating: number, comment: string | null) =>
    unwrap(await api.post<ApiResponse<TrainingProgramDetail>>(`${base}/enrollments/${enrollmentId}/feedback`, { rating, comment }, silent)),

  mine: async () => unwrap(await api.get<ApiResponse<MyTraining>>(`${base}/me`)),
  /** Silent: the profile card hides itself when the caller may not see it. */
  forEmployee: async (employeeId: string) => unwrap(await api.get<ApiResponse<TrainingRecord[]>>(`${base}/employee/${employeeId}`, silent)),
};
