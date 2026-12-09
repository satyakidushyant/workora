import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import { cleanQuery } from '@/features/audit/format';
import type { OutboundSms, OutboundSmsPage, SmsQuery, SmsStatus } from '../types';

const base = '/api/v1/text-messages';

/** The active company's text messages (holders of settings.manage). */
export const textMessagesService = {
  status: async () => unwrap(await api.get<ApiResponse<SmsStatus>>(`${base}/status`)),
  /** Queues a test text to a mobile number. */
  sendTest: async (to: string) => api.post<ApiResponse<OutboundSms>>(`${base}/test`, { to }).then((r) => r.data),
  list: async (q: SmsQuery) => unwrap(await api.get<ApiResponse<OutboundSmsPage>>(base, { params: cleanQuery(q) })),
  retry: async (id: number) => api.post<ApiResponse<OutboundSms>>(`${base}/${id}/retry`, {}).then((r) => r.data),
};
