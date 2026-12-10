/** Text of a support session in the portal (FR-AC.5). */
export const SupportMessages = {
  Starting: 'Opening the organization…',
  StartFailed: 'Could not open the organization',
  NoCode: 'This support link is incomplete. Open the organization again from the admin app.',
  BackToAdmin: 'Back to the admin app',
  Banner: (name: string) => `Workora support: you are viewing ${name}.`,
  ViewOnly: 'View only',
  ChangesAllowed: 'Changes allowed',
  ChangesHint: 'Changes you save here are recorded as made by Workora support, with your reason.',
  Reason: 'Reason',
  Exit: 'Exit',
} as const;

/** The admin app, where Exit returns to. */
export const ADMIN_APP_URL = (process.env.NEXT_PUBLIC_ADMIN_URL ?? 'http://localhost:3001').replace(/\/$/, '');
