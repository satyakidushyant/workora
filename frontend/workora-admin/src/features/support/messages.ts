/** Text of opening an organization in the portal (FR-AC.5). */
export const OpenAsOrganizationMessages = {
  Button: 'Open as organization',
  Title: (name: string) => `Open ${name} in the portal`,
  Description:
    'You see the portal exactly as the organization owner does, in a new tab. Your reason is sent with every request and recorded in the organization\'s support access log.',
  Reason: 'Reason',
  ReasonPlaceholder: 'e.g. Ticket #1234: payroll totals look wrong',
  ReasonRequired: 'Enter why you are opening this organization (at least 5 characters).',
  ReasonTooLong: 'The reason must be at most 500 characters.',
  ReasonOneLine: 'Write the reason on one line.',
  AllowChanges: 'Allow changes',
  AllowChangesHint: 'Leave off to look only. Changes you save are recorded as made by Workora support, with this reason.',
  Open: 'Open portal',
  Cancel: 'Cancel',
  PopupBlocked: 'Your browser blocked the new tab. Allow pop-ups for this site and try again.',
} as const;

/** Where the organization portal runs. */
export const PORTAL_URL = (process.env.NEXT_PUBLIC_PORTAL_URL ?? 'http://localhost:3002').replace(/\/$/, '');
