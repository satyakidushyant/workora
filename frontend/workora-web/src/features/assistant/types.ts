/** What a question is about (backend AssistantTopic). */
export const AssistantTopic = {
  LeaveBalance: 1,
  AttendanceToday: 2,
  AttendanceMonth: 3,
  Payslip: 4,
  Policies: 5,
  Documents: 6,
  Tasks: 7,
  Holidays: 8,
} as const;
export type AssistantTopicCode = (typeof AssistantTopic)[keyof typeof AssistantTopic];

/** Who wrote an answer (backend AssistantSource). */
export const AssistantSource = { BuiltIn: 1, Claude: 2 } as const;
export type AssistantSourceCode = (typeof AssistantSource)[keyof typeof AssistantSource];

export interface AssistantFact { label: string; value: string }

export interface AssistantAnswer {
  reply: string;
  topic: AssistantTopicCode | null;
  source: AssistantSourceCode;
  facts: AssistantFact[];
}

export interface AssistantOptions { topics: AssistantTopicCode[]; claudeEnabled: boolean }

/** An earlier message sent with a question. */
export interface AssistantTurn { fromUser: boolean; text: string }

/** One message on screen. */
export type AssistantEntry =
  | { id: number; kind: 'question'; text: string }
  | { id: number; kind: 'answer'; answer: AssistantAnswer }
  | { id: number; kind: 'error'; text: string };
