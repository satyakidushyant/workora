import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { performanceService as svc } from '../services/performance.service';
import type { GoalQuery, ReviewQuery } from '../types';

export function useCycles(enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.perfCycles(company) : null, () => svc.cycles());
}

export function useCycle(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.perfCycle(company, id), () => svc.cycle(id));
}

export function useReviews(q: ReviewQuery, enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.perfReviews(company, q) : null, () => svc.reviews(q), { keepPreviousData: true });
}

export function useReview(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.perfReview(company, id), () => svc.review(id));
}

export function useMyReviews() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myReviews(company), () => svc.myReviews());
}

export function useMyGoals() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myGoals(company), () => svc.myGoals());
}

export function useGoals(q: GoalQuery, enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.perfGoals(company, q) : null, () => svc.goals(q), { keepPreviousData: true });
}

/** After any performance change. */
export function useRefreshPerformance() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('perf'));
}
