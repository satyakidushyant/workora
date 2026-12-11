import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { EmployeeImportPreview, EmployeeImportResult } from './types';

const base = '/api/v1/employees/import';
const upload = (file: File) => {
  const form = new FormData();
  form.append('file', file, file.name);
  return form;
};

/** Employee import from an .xlsx or .csv file (FR-13.5). */
export const employeeImportService = {
  /** Downloads the template with the active company's branches, departments and designations. */
  template: async () => {
    const res = await api.get<Blob>(`${base}/template`, { responseType: 'blob', silent: true, timeout: 60_000 });
    if (res.data.type.includes('json')) {
      const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
      throw new ApiError(body.message || 'The template could not be made.', res.status);
    }
    const href = URL.createObjectURL(res.data);
    Object.assign(document.createElement('a'), { href, download: 'employee-import-template.xlsx' }).click();
    setTimeout(() => URL.revokeObjectURL(href), 60_000);
  },
  /** Checks the file and lists each row's problems; saves nothing. */
  preview: async (file: File) =>
    unwrap(await api.post<ApiResponse<EmployeeImportPreview>>(`${base}/preview`, upload(file), { silent: true, timeout: 120_000 })),
  /** Adds every employee in the file, or none if any row has a problem. */
  run: async (file: File) =>
    unwrap(await api.post<ApiResponse<EmployeeImportResult>>(base, upload(file), { silent: true, timeout: 120_000 })),
};
