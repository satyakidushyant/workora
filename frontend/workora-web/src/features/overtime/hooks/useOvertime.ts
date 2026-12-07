import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { overtimeService as svc } from '../services/overtime.service';
import type { OvertimeQuery } from '../types';

export function useOvertimeList(q: OvertimeQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.overtime(company, q), () => svc.list(q), { keepPreviousData: true });
}

/** The overtime pay register of the active company for a month. */
export function useOvertimeRegister(year: number, month: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.overtimeRegister(company, year, month), () => svc.register(year, month), { keepPreviousData: true });
}

export function useMyOvertime() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myOvertime(company), () => svc.mine());
}

/** After overtime is requested, cancelled or reviewed. */
export function useRefreshOvertime() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('overtime-'));
}
