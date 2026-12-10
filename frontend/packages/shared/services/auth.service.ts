import { api, sessionCall } from '../lib/axios';
import { unwrap } from '../lib/api-error';
import type { ApiResponse } from '../types/api';
import type { Me } from '../types/me';
import type { SupportSession } from '../store/session.store';

export interface SessionTokens {
  accessToken: string;
  expiresIn: number;
  /** Portal support session (FR-AC.5), when one is open. */
  support?: SupportSession | null;
}

/** Session calls go to the Next.js route handlers, which keep the refresh token in an httpOnly cookie. */
export const authService = {
  login: async (email: string, password: string) =>
    unwrap(await api.post<ApiResponse<SessionTokens>>('/api/session/login', { email, password }, sessionCall)),

  refresh: async () => unwrap(await api.post<ApiResponse<SessionTokens>>('/api/session/refresh', undefined, sessionCall)),

  switchCompany: async (companyUuid: string) =>
    unwrap(await api.post<ApiResponse<SessionTokens>>('/api/session/switch-company', { companyUuid }, sessionCall)),

  me: async () => unwrap(await api.get<ApiResponse<Me>>('/api/v1/auth/me', { silent: true })),

  forgotPassword: async (email: string) =>
    unwrap(await api.post<ApiResponse<unknown>>('/api/v1/auth/forgot-password', { email }, { silent: true, skipAuthRefresh: true })),

  resetPassword: async (body: { email: string; token: string; newPassword: string }) =>
    unwrap(await api.post<ApiResponse<unknown>>('/api/v1/auth/reset-password', body, { silent: true, skipAuthRefresh: true })),
};
