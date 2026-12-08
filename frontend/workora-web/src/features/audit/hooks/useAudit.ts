import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { auditService as svc } from '../services/audit.service';
import type { AuditQuery, SignInQuery } from '../types';

export function useAuditLogs(q: AuditQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.auditLogs(company, q), () => svc.list(q), { keepPreviousData: true });
}

export function useAuditOptions() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.auditOptions(company), () => svc.options());
}

/** One record's history, for its own page. */
export function useRecordHistory(entityName: string, entityId: string) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.auditHistory(company, entityName, entityId), () => svc.history(entityName, entityId));
}

export function useSignIns(q: SignInQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.auditSignIns(company, q), () => svc.signIns(q), { keepPreviousData: true });
}

export function useAuditRetention() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.auditRetention(company), () => svc.retention());
}
