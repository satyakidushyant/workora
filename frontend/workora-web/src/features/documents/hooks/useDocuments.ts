import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { documentService as svc } from '../services/document.service';
import type { DocumentQuery } from '../types';

export function useDocuments(q: DocumentQuery, enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.documents(company, q) : null, () => svc.list(q), { keepPreviousData: true });
}

export function useEmployeeDocuments(employeeId: number, enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.employeeDocuments(company, employeeId) : null, () => svc.forEmployee(employeeId));
}

export function useMyDocuments(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myDocuments(company) : null, () => svc.mine());
}

/** After any document change. */
export function useRefreshDocuments() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('doc'));
}
