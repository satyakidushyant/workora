import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { DocumentInput, DocumentPage, DocumentQuery, DocumentRecord, DocumentUpload, EmployeeDocuments } from '../types';

const base = '/api/v1/documents';
const silent = { silent: true };
const upload = { ...silent, timeout: 120_000 };

function uploadForm(v: DocumentUpload, file: File): FormData {
  const form = new FormData();
  if (v.employeeId != null) form.append('employeeId', String(v.employeeId));
  form.append('title', v.title);
  form.append('category', String(v.category));
  if (v.issueDate) form.append('issueDate', v.issueDate);
  if (v.expiryDate) form.append('expiryDate', v.expiryDate);
  form.append('isShared', String(v.isShared));
  form.append('file', file, file.name);
  return form;
}

/** Documents of the active company: employees' documents and company documents. Files are served only through the API. */
export const documentService = {
  list: async (q: DocumentQuery) => unwrap(await api.get<ApiResponse<DocumentPage>>(base, { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<DocumentRecord>>(`${base}/${id}`)),
  upload: async (v: DocumentUpload, file: File) => unwrap(await api.post<ApiResponse<DocumentRecord>>(base, uploadForm(v, file), upload)),
  update: async (id: number, v: DocumentInput) => unwrap(await api.put<ApiResponse<DocumentRecord>>(`${base}/${id}`, v, silent)),
  replaceFile: async (id: number, file: File) => {
    const form = new FormData();
    form.append('file', file, file.name);
    return unwrap(await api.post<ApiResponse<DocumentRecord>>(`${base}/${id}/file`, form, upload));
  },
  verify: async (id: number) => unwrap(await api.post<ApiResponse<DocumentRecord>>(`${base}/${id}/verify`, null, silent)),
  reject: async (id: number, reason: string) => unwrap(await api.post<ApiResponse<DocumentRecord>>(`${base}/${id}/reject`, { reason }, silent)),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${id}`, silent)),

  mine: async () => unwrap(await api.get<ApiResponse<EmployeeDocuments>>(`${base}/me`)),
  /** Silent: the profile card hides itself when the caller may not see it. */
  forEmployee: async (employeeId: number) => unwrap(await api.get<ApiResponse<EmployeeDocuments>>(`${base}/employee/${employeeId}`, silent)),

  /** Opens the file in a new tab. */
  open: async (id: number) => {
    // Open the tab first so the browser does not treat it as a pop-up after the await.
    const tab = window.open('', '_blank');
    try {
      const res = await api.get<Blob>(`${base}/${id}/file`, { responseType: 'blob', ...silent });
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
