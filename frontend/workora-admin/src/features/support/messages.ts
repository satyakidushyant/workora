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

/** Text of the admin Support view (FR-AC.5). */
export const SupportViewMessages = {
  Tabs: ['Employees', 'Users', 'Departments', 'Designations', 'Branches', 'Leave', 'Payroll', 'Companies', 'Support log'] as const,
  ViewOnly: 'View only',
  ChangesAllowed: 'Changes allowed',
  DescriptionViewOnly: "Read-only. Every request is recorded in the organization's support access log.",
  DescriptionChanges: "Changes you make are recorded as made by Workora support, with your reason, in the organization's audit and support logs.",
  ActionsHint: 'To unlock accounts, activate or deactivate users or send a password link, end this view and open it again with Allow changes.',
  Actions: 'Actions',
  Locked: 'Locked',
  Unlock: 'Unlock',
  Activate: 'Activate',
  Deactivate: 'Deactivate',
  SendLink: 'Send password link',
  UnlockTitle: (name: string) => `Unlock ${name}?`,
  UnlockText: 'Their failed sign-in count is cleared and they can sign in again straight away.',
  ActivateTitle: (name: string) => `Activate ${name}?`,
  ActivateText: 'They can sign in again.',
  DeactivateTitle: (name: string) => `Deactivate ${name}?`,
  DeactivateText: 'They are signed out and cannot sign in until the account is activated again.',
  SendLinkTitle: (email: string) => `Email a password link to ${email}?`,
  SendLinkText: 'They get a link to choose a new password, valid for 24 hours. Nobody else learns the password.',
  Done: 'Done.',
  LeaveStatus: { 1: 'Waiting for manager', 2: 'Waiting for HR', 3: 'Approved', 4: 'Rejected', 5: 'Cancelled' } as Record<number, string>,
  PayrollStatus: { 1: 'Draft', 2: 'Calculated', 3: 'Approved', 4: 'Disbursed', 5: 'Cancelled' } as Record<number, string>,
  OffCycle: 'Off-cycle',
  HeadOffice: 'Head office',
  Active: 'Active',
  Inactive: 'Inactive',
} as const;

/** Where the organization portal runs. */
export const PORTAL_URL = (process.env.NEXT_PUBLIC_PORTAL_URL ?? 'http://localhost:3002').replace(/\/$/, '');
