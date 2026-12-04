import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { exitsService as svc } from '../services/exits.service';

export function useExits(status: number | null) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.exits(company, status), () => svc.list(status), { keepPreviousData: true });
}

/** Loaded only while the start form is open. */
export function useExitCandidates(open: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(open ? keys.exitCandidates(company) : null, () => svc.candidates());
}

export function useMyExit() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myExit(company), () => svc.mine());
}

/** After any exit changes: every list, the candidates and the employee's own. */
export function useRefreshExits() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('exit-'));
}
