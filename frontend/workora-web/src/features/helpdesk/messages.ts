/** User-facing helpdesk messages: toasts and form validation. */
export const HelpdeskMessages = {
  EnterSubject: 'Enter a subject',
  DescribeProblem: 'Describe the problem',
  ChooseCategory: 'Choose a category',
  WriteSomething: 'Write something',
  SayHowSolved: 'Say how the problem was solved',
  SayWhatIsWrong: 'Say what is still wrong',
  ChooseAgent: 'Choose who handles it',
  TicketRaised: (number: string) => `Ticket ${number} raised`,
  TicketUpdated: 'Ticket updated',
  TicketAssigned: 'Ticket assigned',
  TicketTaken: 'The ticket is yours',
  Started: 'Started',
  Resolved: 'Ticket resolved',
  Reopened: 'Ticket reopened',
  Closed: 'Ticket closed',
  Withdrawn: 'Ticket withdrawn',
} as const;
