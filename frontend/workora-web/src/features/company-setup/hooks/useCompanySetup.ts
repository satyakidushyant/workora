import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { companySetupService as svc } from '../services/company-setup.service';
import type { MasterQuery } from '../types';

export function useActiveCompanyRecord() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.company(company), svc.activeCompany, { revalidateIfStale: false });
}

export function useDepartments(q: MasterQuery | null) {
  const company = useActiveCompanyUuid();
  return useSWR(q ? keys.masters(company, 'departments', q) : null, () => svc.departments(q!), { keepPreviousData: true });
}

export function useDesignations(q: MasterQuery | null) {
  const company = useActiveCompanyUuid();
  return useSWR(q ? keys.masters(company, 'designations', q) : null, () => svc.designations(q!), { keepPreviousData: true });
}

export function useBranches(q: MasterQuery | null) {
  const company = useActiveCompanyUuid();
  return useSWR(q ? keys.masters(company, 'branches', q) : null, () => svc.branches(q!), { keepPreviousData: true });
}

/** After a write: refresh every master list and the employee form lookups of the active company. */
export function useRefreshMasters() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && (key[2] === 'masters' || key[2] === 'lookup'));
}
