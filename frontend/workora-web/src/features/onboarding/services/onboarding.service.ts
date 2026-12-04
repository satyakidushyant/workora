import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type {
  ChecklistItem, ChecklistItemInput, EmployeeOnboarding, ExtraItemInput, ItemMove, OnboardingDetail, OnboardingPage, OnboardingQuery,
} from '../types';

const base = '/api/v1/onboarding';
const silent = { silent: true };

/** The onboarding checklist and the onboardings of the active company. */
export const onboardingService = {
  checklist: async () => unwrap(await api.get<ApiResponse<ChecklistItem[]>>(`${base}/checklist`)),
  addChecklistItem: async (v: ChecklistItemInput) => unwrap(await api.post<ApiResponse<ChecklistItem>>(`${base}/checklist`, v, silent)),
  updateChecklistItem: async (id: number, v: ChecklistItemInput) =>
    unwrap(await api.put<ApiResponse<ChecklistItem>>(`${base}/checklist/${id}`, v, silent)),
  removeChecklistItem: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/checklist/${id}`, silent)),
  addSuggested: async () => unwrap(await api.post<ApiResponse<ChecklistItem[]>>(`${base}/checklist/suggested`, null, silent)),

  list: async (q: OnboardingQuery) => unwrap(await api.get<ApiResponse<OnboardingPage>>(base, { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<OnboardingDetail>>(`${base}/${id}`)),
  /** Silent: the profile card hides itself when the caller may not see it. */
  forEmployee: async (employeeId: number) => unwrap(await api.get<ApiResponse<EmployeeOnboarding>>(`${base}/employee/${employeeId}`, silent)),
  mine: async () => unwrap(await api.get<ApiResponse<EmployeeOnboarding>>(`${base}/me`)),
  /** Without a start date the employee's hire date is used. */
  start: async (employeeId: number, startDate?: string) =>
    unwrap(await api.post<ApiResponse<OnboardingDetail>>(base, { employeeId, startDate: startDate || null }, silent)),
  addItem: async (id: number, v: ExtraItemInput) => unwrap(await api.post<ApiResponse<OnboardingDetail>>(`${base}/${id}/items`, v, silent)),
  cancel: async (id: number, reason: string) => unwrap(await api.post<ApiResponse<OnboardingDetail>>(`${base}/${id}/cancel`, { reason }, silent)),

  move: async (itemId: number, move: ItemMove, note?: string) =>
    unwrap(await api.post<ApiResponse<OnboardingDetail>>(`${base}/items/${itemId}/${move}`,
      move === 'send-back' || move === 'waive' ? { note: note ?? '' } : null, silent)),
  upload: async (itemId: number, file: File) => {
    const form = new FormData();
    form.append('file', file, file.name);
    return unwrap(await api.post<ApiResponse<OnboardingDetail>>(`${base}/items/${itemId}/document`, form, { ...silent, timeout: 120_000 }));
  },

  /** Opens a handed-in document in a new tab. */
  openDocument: async (itemId: number) => {
    // Open the tab first so the browser does not treat it as a pop-up after the await.
    const tab = window.open('', '_blank');
    try {
      const res = await api.get<Blob>(`${base}/items/${itemId}/document`, { responseType: 'blob', ...silent });
      if (res.data.type.includes('json')) {
        const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
        throw new ApiError(body.message || 'The document could not be found.', res.status);
      }
      const url = URL.createObjectURL(res.data);
      if (tab) tab.location.href = url;
      else Object.assign(document.createElement('a'), { href: url, target: '_blank', rel: 'noopener' }).click();
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (e) {
      tab?.close();
      throw e;
    }
  },
};
