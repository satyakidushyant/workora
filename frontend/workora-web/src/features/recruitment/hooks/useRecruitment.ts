import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { recruitmentService as svc } from '../services/recruitment.service';
import type { CandidateQuery, JobQuery, OfferQuery } from '../types';

export function useJobs(q: JobQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.jobs(company, q), () => svc.jobs(q), { keepPreviousData: true });
}

export function useJob(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.job(company, id), () => svc.job(id));
}

export function useCandidates(q: CandidateQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.candidates(company, q), () => svc.candidates(q), { keepPreviousData: true });
}

export function useCandidate(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.candidate(company, id), () => svc.candidate(id));
}

export function useOffers(q: OfferQuery, enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.offers(company, q) : null, () => svc.offers(q), { keepPreviousData: true });
}

export function useMyInterviews() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myInterviews(company), () => svc.myInterviews());
}

/** After any recruitment change: postings, candidates, offers and interviews of the active company. */
export function useRefreshRecruitment() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('rec-'));
}
