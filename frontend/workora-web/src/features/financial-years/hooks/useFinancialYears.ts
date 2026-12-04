import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { financialYearsService as svc } from '../services/financial-years.service';

export function useFinancialYears() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.financialYears(company), () => svc.list());
}

/** After a change: refresh every financial year list of the active company. */
export function useRefreshFinancialYears() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('fy-'));
}
