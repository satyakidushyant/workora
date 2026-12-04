import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { Holiday, HolidayCalendar, HolidayImportResult, HolidayInput, WeeklyOff } from '../types';

const base = '/api/v1/holidays';

/** The active company's holiday calendar and weekly days off. */
export const holidaysService = {
  calendar: async (year: number, branchId: number | null) =>
    unwrap(await api.get<ApiResponse<HolidayCalendar>>(base, { params: { year, branchId: branchId ?? undefined } })),
  create: async (h: HolidayInput) => unwrap(await api.post<ApiResponse<Holiday>>(base, h)),
  update: async (id: number, h: HolidayInput) => unwrap(await api.put<ApiResponse<Holiday>>(`${base}/${id}`, h)),
  remove: async (id: number) => unwrap(await api.delete<ApiResponse<boolean>>(`${base}/${id}`)),
  import: async (holidays: HolidayInput[]) => unwrap(await api.post<ApiResponse<HolidayImportResult>>(`${base}/import`, { holidays })),
  setWeeklyOff: async (w: WeeklyOff) => unwrap(await api.put<ApiResponse<WeeklyOff>>('/api/v1/weekly-offs', w)),
};
