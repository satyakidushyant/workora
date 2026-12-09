import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { textMessagesService as svc } from '../services/text-messages.service';
import type { SmsQuery } from '../types';

export function useSmsStatus() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.smsStatus(company), () => svc.status());
}

export function useTextMessages(q: SmsQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.textMessages(company, q), () => svc.list(q), { keepPreviousData: true });
}
