import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { loansService as svc } from '../services/loans.service';
import type { LoanQuery } from '../types';

export function useLoans(q: LoanQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.loans(company, q), () => svc.list(q), { keepPreviousData: true });
}

/** One loan with its schedule; null loads nothing. */
export function useLoan(id: number | null) {
  const company = useActiveCompanyUuid();
  return useSWR(id ? keys.loan(company, id) : null, () => svc.get(id as number));
}

export function useMyLoans() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myLoans(company), () => svc.mine());
}

/** After a loan is requested, approved or rejected. */
export function useRefreshLoans() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('loans-'));
}
