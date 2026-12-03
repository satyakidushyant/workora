import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { employeesService } from '../services/employees.service';
import type { EmployeeQuery } from '../types';

export function useEmployees(q: EmployeeQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.employees(company, q), () => employeesService.list(q), { keepPreviousData: true });
}

export function useEmployee(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(Number.isFinite(id) ? keys.employee(company, String(id)) : null, () => employeesService.get(id));
}

export function useLookup(kind: 'departments' | 'designations' | 'branches') {
  const company = useActiveCompanyUuid();
  return useSWR(keys.lookups(company, kind), () => employeesService.lookup(kind));
}
