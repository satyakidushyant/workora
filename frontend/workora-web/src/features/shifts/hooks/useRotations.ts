import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { rotationsService } from '../services/rotations.service';

export function useRotations() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.rotations(company), rotationsService.list);
}

export function useRotationMembers(uuid: string | null) {
  const company = useActiveCompanyUuid();
  return useSWR(uuid ? keys.rotationMembers(company, uuid) : null, () => rotationsService.members(uuid!));
}

export function useRosterGrid(year: number, month: number, departmentId: string | null) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.rosterGrid(company, year, month, departmentId), () => rotationsService.grid(year, month, departmentId), { keepPreviousData: true });
}

/** After a rotation or its people change: refresh rotations, the grid, the roster list and attendance views that show shifts. */
export function useRefreshRotations() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () =>
    mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company
      && ['rotations', 'rotation-members', 'roster-grid', 'roster', 'attendance-daily', 'swap-options'].includes(key[2] as string));
}
