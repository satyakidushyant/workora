import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { announcementsService } from '../services/announcements.service';

export function useAnnouncements() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.announcements(company), announcementsService.list);
}

/** Refreshes the HR list and every dashboard's people widgets. */
export function useRefreshAnnouncements() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => Promise.all([mutate(keys.announcements(company)), mutate(keys.myPeople(company))]);
}
