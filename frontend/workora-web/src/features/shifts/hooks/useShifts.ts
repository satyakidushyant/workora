import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { shiftsService } from '../services/shifts.service';
import type { ShiftQuery } from '../types';

export function useShifts(q: ShiftQuery | null) {
  const company = useActiveCompanyUuid();
  return useSWR(q ? keys.shifts(company, q) : null, () => shiftsService.list(q!), { keepPreviousData: true });
}

/** Up to 100 shifts for pickers. */
export function useShiftOptions() {
  return useShifts({ pageNumber: 1, pageSize: 100 });
}

export function useRoster(year: number, month: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.roster(company, year, month), () => shiftsService.roster(year, month), { keepPreviousData: true });
}

/** After a shift or assignment change: refresh shift lists, rosters and the attendance views that show shifts. */
export function useRefreshShifts() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () =>
    mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && ['shifts', 'roster', 'attendance-daily'].includes(key[2] as string));
}
