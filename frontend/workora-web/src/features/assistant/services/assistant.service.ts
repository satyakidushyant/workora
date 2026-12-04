import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { AssistantAnswer, AssistantOptions, AssistantTurn } from '../types';

const base = '/api/v1/ai';

/** The AI assistant: what the caller may ask about, and answers. */
export const assistantService = {
  options: async () => unwrap(await api.get<ApiResponse<AssistantOptions>>(`${base}/options`)),
  ask: async (question: string, history: AssistantTurn[]) =>
    unwrap(await api.post<ApiResponse<AssistantAnswer>>(`${base}/ask`, { question, history }, { silent: true, timeout: 120_000 })),
};
