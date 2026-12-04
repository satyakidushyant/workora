import { describe, expect, it } from 'vitest';
import { historyOf, MAX_TURN_LENGTH } from './format';
import { AssistantSource, type AssistantEntry } from './types';

const answer = (id: number, reply: string): AssistantEntry =>
  ({ id, kind: 'answer', answer: { reply, topic: null, source: AssistantSource.BuiltIn, facts: [] } });

describe('assistant history', () => {
  it('sends questions and answers, not errors', () => {
    const entries: AssistantEntry[] = [
      { id: 1, kind: 'question', text: 'Leave?' }, answer(2, 'Here is your leave.'),
      { id: 3, kind: 'question', text: 'Again?' }, { id: 4, kind: 'error', text: 'Failed' },
    ];
    expect(historyOf(entries)).toEqual([
      { fromUser: true, text: 'Leave?' }, { fromUser: false, text: 'Here is your leave.' }, { fromUser: true, text: 'Again?' },
    ]);
  });

  it('keeps the latest ten and cuts long ones', () => {
    const entries: AssistantEntry[] = Array.from({ length: 12 }, (_, i) => ({ id: i, kind: 'question', text: `q${i}` }));
    expect(historyOf(entries).map((t) => t.text)).toEqual(['q2', 'q3', 'q4', 'q5', 'q6', 'q7', 'q8', 'q9', 'q10', 'q11']);
    expect(historyOf([answer(1, 'x'.repeat(5000))])[0]?.text).toHaveLength(MAX_TURN_LENGTH);
  });
});
