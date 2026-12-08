import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { ConsolidatedPayroll, ConsolidatedPayrollQuery } from '../types';

/** Payroll of every company the user may see, month by month (read-only). */
export const consolidatedPayrollService = {
  get: async (q: ConsolidatedPayrollQuery) =>
    unwrap(await api.get<ApiResponse<ConsolidatedPayroll>>('/api/v1/payroll/consolidated', { params: q })),
};
