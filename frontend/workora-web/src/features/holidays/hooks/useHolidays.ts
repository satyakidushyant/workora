import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { holidaysService as svc } from '../services/holidays.service';

export function useHolidayCalendar(year: number, branchId: string | null) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.holidays(company, year, branchId), () => svc.calendar(year, branchId));
}

export function useWeeklyOffPolicies() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.weeklyOffPolicies(company), () => svc.policies());
}

/** After a change: refresh every holiday list of the active company. */
export function useRefreshHolidays() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('hol'));
}
