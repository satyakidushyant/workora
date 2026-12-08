import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { emailsService as svc } from '../services/emails.service';
import type { EmailQuery } from '../types';

export function useEmailSettings() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.emailSettings(company), () => svc.settings());
}

export function useEmailTemplates() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.emailTemplates(company), () => svc.templates());
}

export function useEmails(q: EmailQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.emails(company, q), () => svc.list(q), { keepPreviousData: true });
}
