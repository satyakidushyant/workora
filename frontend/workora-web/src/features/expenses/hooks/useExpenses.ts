import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { expensesService as svc } from '../services/expenses.service';
import type { ExpenseQuery } from '../types';

export function useExpenses(q: ExpenseQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.expenses(company, q), () => svc.list(q), { keepPreviousData: true });
}

export function useMyExpenses() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myExpenses(company), () => svc.mine());
}

/** After a claim is submitted or reviewed. */
export function useRefreshExpenses() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('expenses-'));
}
