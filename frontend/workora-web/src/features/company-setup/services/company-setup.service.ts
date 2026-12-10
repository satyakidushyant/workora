import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { Branch, BranchInput, CompanyRecord, Department, DepartmentInput, Designation, DesignationInput, MasterQuery } from '../types';

const list = async <T>(path: string, q: MasterQuery) => unwrap(await api.get<ApiResponse<PagedResult<T>>>(path, { params: q }));
const silent = { silent: true };

/** Departments, designations and branches of the active company. Writes are checked against the company server-side. */
export const companySetupService = {
  activeCompany: async () => unwrap(await api.get<ApiResponse<CompanyRecord>>('/api/v1/companies/current')),
  /** The active company's logo as an object URL, fetched with the caller's sign-in; the caller revokes it. */
  logoUrl: async () => {
    const res = await api.get<Blob>('/api/v1/companies/current/logo', { responseType: 'blob', ...silent });
    if (res.data.type.includes('json')) return null;
    return URL.createObjectURL(res.data);
  },
  /** Uploads or replaces the active company's logo (PNG or JPEG). */
  uploadLogo: async (file: File) => {
    const form = new FormData();
    form.append('file', file, file.name);
    return unwrap(await api.post<ApiResponse<CompanyRecord>>('/api/v1/companies/current/logo', form, { ...silent, timeout: 60_000 }));
  },
  /** Removes the active company's logo. */
  removeLogo: async () => unwrap(await api.delete<ApiResponse<CompanyRecord>>('/api/v1/companies/current/logo', silent)),
  /** Saves the active company's profile and statutory registrations. */
  updateActiveCompany: async (body: Record<string, unknown>) =>
    unwrap(await api.put<ApiResponse<CompanyRecord>>('/api/v1/companies/current', body, silent)),

  departments: (q: MasterQuery) => list<Department>('/api/v1/departments', q),
  createDepartment: async (companyId: number, input: DepartmentInput) =>
    unwrap(await api.post<ApiResponse<Department>>('/api/v1/departments', { companyId, ...input }, silent)),
  updateDepartment: async (id: number, input: DepartmentInput) =>
    unwrap(await api.put<ApiResponse<Department>>(`/api/v1/departments/${id}`, { id, ...input }, silent)),
  deleteDepartment: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`/api/v1/departments/${id}`, silent)),

  designations: (q: MasterQuery) => list<Designation>('/api/v1/designations', q),
  createDesignation: async (input: DesignationInput) =>
    unwrap(await api.post<ApiResponse<Designation>>('/api/v1/designations', input, silent)),
  updateDesignation: async (id: number, input: DesignationInput) =>
    unwrap(await api.put<ApiResponse<Designation>>(`/api/v1/designations/${id}`, { id, ...input }, silent)),
  deleteDesignation: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`/api/v1/designations/${id}`, silent)),

  branches: (q: MasterQuery) => list<Branch>('/api/v1/branches', q),
  createBranch: async (companyId: number, input: BranchInput) =>
    unwrap(await api.post<ApiResponse<Branch>>('/api/v1/branches', { companyId, ...input }, silent)),
  updateBranch: async (id: number, input: BranchInput) =>
    unwrap(await api.put<ApiResponse<Branch>>(`/api/v1/branches/${id}`, { id, ...input }, silent)),
  deleteBranch: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`/api/v1/branches/${id}`, silent)),
};
