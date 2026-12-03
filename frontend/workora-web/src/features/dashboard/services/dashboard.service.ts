import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';

export interface DashboardSummary {
  totalEmployees: number;
  activeEmployees: number;
  onLeaveToday: number;
  presentToday: number;
  monthlyPayrollCost: number;
}

export const dashboardService = {
  summary: async () => unwrap(await api.get<ApiResponse<DashboardSummary>>('/api/v1/dashboard/summary')),
};
