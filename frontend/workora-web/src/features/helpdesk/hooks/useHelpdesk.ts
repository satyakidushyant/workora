import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { helpdeskService as svc } from '../services/helpdesk.service';
import type { MyTicketsView, TicketQuery } from '../types';

export function useTicketQueue(q: TicketQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.tickets(company, q), () => svc.queue(q), { keepPreviousData: true });
}

export function useMyTickets(view: MyTicketsView) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myTickets(company, view), () => svc.mine(view));
}

export function useTicket(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.ticket(company, id), () => svc.get(id));
}

/** After any ticket change. */
export function useRefreshTickets() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('ticket'));
}
