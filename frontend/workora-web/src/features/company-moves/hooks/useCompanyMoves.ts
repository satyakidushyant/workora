import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { companyMovesService as svc } from '../services/company-moves.service';

/** Loaded only while the move dialog is open. */
export function useMoveOptions(employeeId: number, open: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(open ? keys.moveOptions(company, employeeId) : null, () => svc.options(employeeId));
}

export function useEmployeeRecords(employeeId: number, enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.employeeRecords(company, employeeId) : null, () => svc.records(employeeId));
}

/** After a move: the options and records of every employee. */
export function useRefreshCompanyMoves() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company
    && (key[2] === 'move-options' || key[2] === 'employee-records'));
}
