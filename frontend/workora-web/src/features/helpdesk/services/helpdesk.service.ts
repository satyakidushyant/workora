import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { MyTicketsView, Ticket, TicketCategoryCode, TicketDetail, TicketInput, TicketMove, TicketPage, TicketPriorityCode, TicketQuery } from '../types';

const base = '/api/v1/helpdesk/tickets';
const silent = { silent: true };

/** Helpdesk tickets of the active company. */
export const helpdeskService = {
  queue: async (q: TicketQuery) => unwrap(await api.get<ApiResponse<TicketPage>>(base, { params: q })),
  mine: async (view: MyTicketsView) =>
    unwrap(await api.get<ApiResponse<Ticket[]>>(`${base}/me`, { params: { view: view === 'assigned' ? 2 : 1 } })),
  get: async (id: string) => unwrap(await api.get<ApiResponse<TicketDetail>>(`${base}/${id}`)),
  raise: async (v: TicketInput) => unwrap(await api.post<ApiResponse<TicketDetail>>(base, v, silent)),
  triage: async (id: string, category: TicketCategoryCode, priority: TicketPriorityCode) =>
    unwrap(await api.put<ApiResponse<TicketDetail>>(`${base}/${id}`, { category, priority }, silent)),
  /** Without an agent the caller takes the ticket. */
  assign: async (id: string, assigneeId?: string) =>
    unwrap(await api.post<ApiResponse<TicketDetail>>(`${base}/${id}/assign`, { assigneeId: assigneeId ?? null }, silent)),
  move: async (id: string, move: TicketMove, comment?: string) =>
    unwrap(await api.post<ApiResponse<TicketDetail>>(`${base}/${id}/${move}`, { comment: comment || null }, silent)),
  comment: async (id: string, body: string, internal: boolean) =>
    unwrap(await api.post<ApiResponse<TicketDetail>>(`${base}/${id}/comments`, { body, internal }, silent)),
};
