import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type {
  PolicyAckPage, PolicyAckQuery, PolicyCreateInput, PolicyDetail, PolicyDetailsInput, PolicyDraftInput, PolicyPage, PolicyQuery, PolicyVersion,
} from '../types';

const base = '/api/v1/policies';
const silent = { silent: true };

/** Policies of the active company, their versions and acknowledgments. */
export const policyService = {
  list: async (q: PolicyQuery) => unwrap(await api.get<ApiResponse<PolicyPage>>(base, { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<PolicyDetail>>(`${base}/${id}`)),
  create: async (v: PolicyCreateInput) => unwrap(await api.post<ApiResponse<PolicyDetail>>(base, v, silent)),
  update: async (id: number, v: PolicyDetailsInput) => unwrap(await api.put<ApiResponse<PolicyDetail>>(`${base}/${id}`, v, silent)),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${id}`, silent)),
  publish: async (id: number) => unwrap(await api.post<ApiResponse<PolicyDetail>>(`${base}/${id}/publish`, null, silent)),
  archive: async (id: number) => unwrap(await api.post<ApiResponse<PolicyDetail>>(`${base}/${id}/archive`, null, silent)),
  restore: async (id: number) => unwrap(await api.post<ApiResponse<PolicyDetail>>(`${base}/${id}/restore`, null, silent)),
  acknowledge: async (id: number, versionNumber: number) =>
    unwrap(await api.post<ApiResponse<PolicyDetail>>(`${base}/${id}/acknowledge`, { versionNumber }, silent)),
  acknowledgments: async (id: number, q: PolicyAckQuery) =>
    unwrap(await api.get<ApiResponse<PolicyAckPage>>(`${base}/${id}/acknowledgments`, { params: q })),

  startVersion: async (id: number) => unwrap(await api.post<ApiResponse<PolicyDetail>>(`${base}/${id}/versions`, null, silent)),
  saveDraft: async (id: number, v: PolicyDraftInput) => unwrap(await api.put<ApiResponse<PolicyDetail>>(`${base}/${id}/draft`, v, silent)),
  discardDraft: async (id: number) => unwrap(await api.delete<ApiResponse<PolicyDetail>>(`${base}/${id}/draft`, silent)),
  attachFile: async (id: number, file: File) => {
    const form = new FormData();
    form.append('file', file, file.name);
    return unwrap(await api.post<ApiResponse<PolicyDetail>>(`${base}/${id}/draft/file`, form, { ...silent, timeout: 120_000 }));
  },
  removeFile: async (id: number) => unwrap(await api.delete<ApiResponse<PolicyDetail>>(`${base}/${id}/draft/file`, silent)),
  version: async (id: number, versionId: number) => unwrap(await api.get<ApiResponse<PolicyVersion>>(`${base}/${id}/versions/${versionId}`)),

  /** Opens a version's file in a new tab. */
  openFile: async (versionId: number) => {
    // Open the tab first so the browser does not treat it as a pop-up after the await.
    const tab = window.open('', '_blank');
    try {
      const res = await api.get<Blob>(`${base}/versions/${versionId}/file`, { responseType: 'blob', ...silent });
      if (res.data.type.includes('json')) {
        const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
        throw new ApiError(body.message || 'The file could not be found.', res.status);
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
