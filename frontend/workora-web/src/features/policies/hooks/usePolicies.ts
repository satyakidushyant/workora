import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { policyService as svc } from '../services/policy.service';
import type { PolicyAckQuery, PolicyQuery } from '../types';

export function usePolicies(q: PolicyQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.policies(company, q), () => svc.list(q), { keepPreviousData: true });
}

export function usePolicy(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.policy(company, id), () => svc.get(id));
}

export function usePolicyAcknowledgments(id: number, q: PolicyAckQuery, enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.policyAcknowledgments(company, id, q) : null, () => svc.acknowledgments(id, q), { keepPreviousData: true });
}

export function usePolicyVersion(id: number, versionId: number | null) {
  const company = useActiveCompanyUuid();
  return useSWR(versionId != null ? keys.policyVersion(company, id, versionId) : null, () => svc.version(id, versionId!));
}

/** After any policy change. */
export function useRefreshPolicies() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('pol'));
}
