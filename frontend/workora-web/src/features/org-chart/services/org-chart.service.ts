import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { OrgChart } from '../types';

/** The organization chart of the active company, or of every company (organization admins). */
export const orgChartService = {
  get: async (allCompanies: boolean) =>
    unwrap(await api.get<ApiResponse<OrgChart>>('/api/v1/org-chart', { params: allCompanies ? { allCompanies: true } : undefined })),
};
