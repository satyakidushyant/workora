import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { shiftsService } from '../services/shifts.service';
import type { ShiftQuery, ShiftSwapStatusCode } from '../types';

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

export function useShiftSwaps(status?: ShiftSwapStatusCode) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.shiftSwaps(company, status), () => shiftsService.swaps(status), { keepPreviousData: true });
}

/** The viewer's shift on a day and the colleagues they could swap with; nothing until a day is chosen. */
export function useSwapOptions(date: string | null) {
  const company = useActiveCompanyUuid();
  return useSWR(date ? keys.swapOptions(company, date) : null, () => shiftsService.swapOptions(date!));
}

/** After a swap changes: refresh the swaps, the request form and the roster (an approval changes it). */
export function useRefreshSwaps() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () =>
    mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && ['shift-swaps', 'swap-options', 'roster', 'roster-grid'].includes(key[2] as string));
}

/** After a shift or assignment change: refresh shift lists, rosters and the attendance views that show shifts. */
export function useRefreshShifts() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () =>
    mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && ['shifts', 'roster', 'roster-grid', 'rotations', 'rotation-members', 'attendance-daily', 'swap-options'].includes(key[2] as string));
}
