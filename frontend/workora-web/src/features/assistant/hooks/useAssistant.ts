import { useRef, useState } from 'react';
import useSWR from 'swr';
import { ApiError } from '@workora/shared/lib/api-error';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { historyOf } from '../format';
import { AssistantMessages } from '../messages';
import { assistantService as svc } from '../services/assistant.service';
import type { AssistantEntry } from '../types';

export function useAssistantOptions() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.assistantOptions(company), () => svc.options());
}

/** The conversation on screen; it lives only on this page and is not saved. */
export function useConversation() {
  const [entries, setEntries] = useState<AssistantEntry[]>([]);
  const [asking, setAsking] = useState(false);
  const next = useRef(1);

  const ask = async (question: string) => {
    const text = question.trim();
    if (!text || asking) return;
    const history = historyOf(entries);
    setEntries((e) => [...e, { id: next.current++, kind: 'question', text }]);
    setAsking(true);
    try {
      const answer = await svc.ask(text, history);
      setEntries((e) => [...e, { id: next.current++, kind: 'answer', answer }]);
    } catch (err) {
      const message = ApiError.from(err).message || AssistantMessages.Failed;
      setEntries((e) => [...e, { id: next.current++, kind: 'error', text: message }]);
    } finally {
      setAsking(false);
    }
  };

  return { entries, asking, ask, clear: () => setEntries([]) };
}
