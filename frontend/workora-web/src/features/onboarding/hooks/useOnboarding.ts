import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { onboardingService as svc } from '../services/onboarding.service';
import type { OnboardingQuery } from '../types';

export function useChecklist(enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.onboardingChecklist(company) : null, () => svc.checklist());
}

export function useOnboardings(q: OnboardingQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.onboardings(company, q), () => svc.list(q), { keepPreviousData: true });
}

export function useOnboarding(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.onboarding(company, id), () => svc.get(id));
}

export function useEmployeeOnboarding(employeeId: number, enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.employeeOnboarding(company, employeeId) : null, () => svc.forEmployee(employeeId));
}

export function useMyOnboarding(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myOnboarding(company) : null, () => svc.mine());
}

/** After any onboarding or checklist change. */
export function useRefreshOnboarding() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('onb'));
}
