import { AssistantTopic, type AssistantTopicCode } from './types';

/** User-facing assistant texts. */
export const AssistantMessages = {
  Title: 'Ask Workora',
  Description: 'Questions about your leave, attendance, pay, documents, tasks, policies and holidays, answered from your own Workora data.',
  BuiltInNote: 'Answers come from Workora itself. Nothing you type leaves Workora.',
  ClaudeNote: 'Questions are answered by Claude. Only your question, this conversation and the Workora data you are allowed to see are sent.',
  Placeholder: 'Ask a question',
  Send: 'Ask',
  Clear: 'Start over',
  Try: 'Try asking',
  Empty: 'Ask a question, or pick one below.',
  NoTopics: 'There is nothing you can ask about yet: your role does not include any of the topics.',
  Failed: 'The question could not be answered. Try again.',
  ByClaude: 'Answered by Claude',
  BuiltIn: 'Answered by Workora',
  You: 'You',
  Assistant: 'Workora',
  Open: 'Open',
  TooLong: 'Keep the question under 1,000 characters.',
} as const;

/** Each topic's label, a sample question and the page with the details. */
export const TopicInfo: Record<AssistantTopicCode, { label: string; sample: string; href?: string }> = {
  [AssistantTopic.LeaveBalance]: { label: 'My leave', sample: 'How many leaves do I have left?', href: '/app/leave/my' },
  [AssistantTopic.AttendanceToday]: { label: 'My day', sample: 'Did I check in today?', href: '/app/my/today' },
  [AssistantTopic.AttendanceMonth]: { label: 'My attendance', sample: 'How is my attendance this month?', href: '/app/my/attendance' },
  [AssistantTopic.Payslip]: { label: 'My payslips', sample: 'Show me my latest payslip', href: '/app/my/payslips' },
  [AssistantTopic.Policies]: { label: 'Policies', sample: 'What is the leave policy?', href: '/app/policies' },
  [AssistantTopic.Documents]: { label: 'My documents', sample: 'Which of my documents need attention?', href: '/app/my/documents' },
  [AssistantTopic.Tasks]: { label: 'My tasks', sample: 'What tasks do I have?', href: '/app/my/tasks' },
  [AssistantTopic.Holidays]: { label: 'Holidays', sample: 'When is the next holiday?' },
};
