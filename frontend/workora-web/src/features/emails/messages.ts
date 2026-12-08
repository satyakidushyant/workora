/** User-facing email settings texts. */
export const EmailMessages = {
  Title: 'Email',
  Description: 'Who your emails come from, how notification and offer-letter emails are worded, and every email sent from this company.',
  Back: 'Settings',
  OpenEmail: 'Email settings',
  Sender: 'Sender',
  Wording: 'Wording',
  Sent: 'Sent emails',

  SenderTitle: 'Who emails come from',
  SenderIntro: 'Leave a field empty to use the company\'s name and contact email.',
  FromName: 'Sender name',
  ReplyTo: 'Reply-to address',
  ReplyToHint: 'Replies go here, for example your HR mailbox.',
  DefaultIs: (v: string | null) => (v ? `Default: ${v}` : 'Default: none'),
  Save: 'Save',
  Discard: 'Discard',
  SaveFailed: 'The settings could not be saved.',
  SendTest: 'Send me a test email',
  TestFailed: 'The test email could not be queued.',
  DeliveryTitle: 'Delivery',
  Delivery: (d: string) =>
    d === 'Smtp' ? 'Emails are delivered through this Workora\'s mail server.'
      : d === 'Pickup' ? 'Emails are written to a folder on the server instead of being delivered.'
        : 'Email delivery is not set up on this Workora yet. Emails are recorded below but not delivered.',
  NotificationsSwitch: 'Whether notifications are also emailed is set under Settings, Notifications.',

  Custom: 'Your wording',
  Standard: 'Workora wording',
  Subject: 'Subject',
  Body: 'Text',
  BodyHint: 'Plain text. A blank line starts a new paragraph and links become clickable.',
  Placeholders: 'Placeholders',
  PlaceholdersHint: 'Click one to add it where the cursor is.',
  LinkNeeded: 'Keep {{link}} so the recipient can open it.',
  Preview: 'Preview',
  PreviewTitle: (name: string) => `Preview: ${name}`,
  PreviewFailed: 'The preview could not be made.',
  PreviewFrom: 'From',
  PreviewReplyTo: 'Reply to',
  PreviewSubject: 'Subject',
  PreviewFrame: 'Email preview',
  Reset: 'Use Workora wording',
  ResetTitle: 'Use Workora\'s wording?',
  ResetText: 'Your wording of this email will be removed.',
  ResetFailed: 'The wording could not be reset.',
  Close: 'Close',
  LastChanged: (on: string) => `Changed ${on}`,

  Status: 'Status',
  AnyStatus: 'Any status',
  Search: 'Search',
  SearchPlaceholder: 'Address, name or subject',
  To: 'To',
  Kind: 'Email',
  Queued: 'Queued',
  Attempts: 'Tries',
  NextTry: (at: string) => `Next try ${at}`,
  SentOn: (at: string) => `Sent ${at}`,
  Retry: 'Send again',
  RetryFailed: 'The email could not be sent again.',
  NoEmails: 'No emails match these filters.',
  Total: (n: number) => `${n.toLocaleString('en-IN')} ${n === 1 ? 'email' : 'emails'}`,
  BodiesNote: 'The text of an email is removed once it is sent; only the subject and recipient are kept, for 90 days.',
} as const;

export const kindLabels: Record<number, string> = {
  1: 'Password reset', 2: 'Welcome', 3: 'Offer letter', 4: 'Notification', 5: 'Test', 6: 'Account locked', 7: 'Workora notice',
};

export const statusLabels: Record<number, string> = { 1: 'Waiting', 2: 'Sent', 3: 'Failed' };
