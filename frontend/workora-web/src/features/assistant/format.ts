import type { AssistantEntry, AssistantTurn } from './types';

/** Most earlier messages sent with a question, and the longest each may be (backend AssistantLimits). */
export const MAX_HISTORY = 10;
export const MAX_TURN_LENGTH = 4000;
export const MAX_QUESTION_LENGTH = 1000;

/** The conversation so far as earlier messages: questions and answers only, the latest ten, each cut to the length the API takes. */
export function historyOf(entries: AssistantEntry[]): AssistantTurn[] {
  const turns: AssistantTurn[] = [];
  for (const e of entries) {
    if (e.kind === 'question') turns.push({ fromUser: true, text: e.text });
    else if (e.kind === 'answer') turns.push({ fromUser: false, text: e.answer.reply });
  }
  return turns
    .filter((t) => t.text.trim().length > 0)
    .slice(-MAX_HISTORY)
    .map((t) => ({ ...t, text: t.text.slice(0, MAX_TURN_LENGTH) }));
}
