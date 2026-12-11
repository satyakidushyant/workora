import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse, PagedResult } from '@workora/shared/types/api';
import type { Announcement, AnnouncementInput } from '../types';

export const announcementsService = {
  // HR sees at most the latest 100; announcements are short-lived, so one page is enough.
  list: async () => unwrap(await api.get<ApiResponse<PagedResult<Announcement>>>('/api/v1/announcements', { params: { pageNumber: 1, pageSize: 100 } })).items,
  current: async () => unwrap(await api.get<ApiResponse<Announcement[]>>('/api/v1/announcements/current')),
  create: async (input: AnnouncementInput) => unwrap(await api.post<ApiResponse<Announcement>>('/api/v1/announcements', input)),
  update: async (uuid: string, input: AnnouncementInput) => unwrap(await api.put<ApiResponse<Announcement>>(`/api/v1/announcements/${uuid}`, input)),
  remove: async (uuid: string) => unwrap(await api.delete<ApiResponse<unknown>>(`/api/v1/announcements/${uuid}`)),
};
