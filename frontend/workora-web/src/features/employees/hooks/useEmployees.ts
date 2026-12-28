import useSWR, { useSWRConfig } from 'swr';
import { isUuid } from '@workora/shared/lib/ids';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { employeesService } from '../services/employees.service';
import type { EmployeeQuery } from '../types';

export function useEmployees(q: EmployeeQuery | null) {
  const company = useActiveCompanyUuid();
  return useSWR(q ? keys.employees(company, q) : null, () => employeesService.list(q!), { keepPreviousData: true });
}

export function useEmployee(id: string) {
  const company = useActiveCompanyUuid();
  return useSWR(isUuid(id) ? keys.employee(company, id) : null, () => employeesService.get(id));
}

export function useDirectReports(id: string) {
  const company = useActiveCompanyUuid();
  return useSWR(isUuid(id) ? keys.directReports(company, id) : null, () => employeesService.directReports(id));
}

export function useLookup(kind: 'departments' | 'designations' | 'branches') {
  const company = useActiveCompanyUuid();
  return useSWR(keys.lookups(company, kind), () => employeesService.lookup(kind));
}

/** After a change to one employee: refresh the profile, lists and reporting lines of the active company. */
export function useRefreshEmployees() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () =>
    mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && ['employee', 'employees', 'direct-reports', 'dashboard'].includes(key[2] as string));
}
