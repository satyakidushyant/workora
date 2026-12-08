import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import { cleanQuery } from '@/features/audit/format';
import type { EmailKindCode, EmailPreview, EmailQuery, EmailSettings, EmailTemplate, OutboundEmail, OutboundEmailPage } from '../types';

const base = '/api/v1/emails';

/** The active company's sender, email wording and email log (holders of settings.manage). */
export const emailsService = {
  settings: async () => unwrap(await api.get<ApiResponse<EmailSettings>>(`${base}/settings`)),
  saveSettings: async (fromName: string | null, replyTo: string | null) =>
    api.put<ApiResponse<EmailSettings>>(`${base}/settings`, { fromName, replyTo }).then((r) => r.data),
  /** Queues a test email to the caller. */
  sendTest: async () => api.post<ApiResponse<OutboundEmail>>(`${base}/test`, {}).then((r) => r.data),

  templates: async () => unwrap(await api.get<ApiResponse<EmailTemplate[]>>(`${base}/templates`)),
  saveTemplate: async (kind: EmailKindCode, subject: string, body: string) =>
    api.put<ApiResponse<EmailTemplate>>(`${base}/templates/${kind}`, { subject, body }).then((r) => r.data),
  resetTemplate: async (kind: EmailKindCode) => api.delete<ApiResponse<EmailTemplate>>(`${base}/templates/${kind}`).then((r) => r.data),
  /** The wording filled with sample values. */
  preview: async (kind: EmailKindCode, subject: string, body: string) =>
    unwrap(await api.post<ApiResponse<EmailPreview>>(`${base}/templates/${kind}/preview`, { subject, body })),

  list: async (q: EmailQuery) => unwrap(await api.get<ApiResponse<OutboundEmailPage>>(base, { params: cleanQuery(q) })),
  retry: async (id: number) => api.post<ApiResponse<OutboundEmail>>(`${base}/${id}/retry`, {}).then((r) => r.data),
};
