import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { salaryRevisionsService as svc } from '../services/salary-revisions.service';

export function useSalaryRevisions(status: number | null) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.salaryRevisions(company, status), () => svc.list(status), { keepPreviousData: true });
}

/** Loaded only while the propose form is open. */
export function useSalaryRevisionOptions(open: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(open ? keys.salaryRevisionOptions(company) : null, () => svc.options());
}

/** After a revision is proposed, decided or withdrawn: every list and the form's options. */
export function useRefreshSalaryRevisions() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('srv-'));
}
