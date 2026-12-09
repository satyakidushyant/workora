/** Words of the text message settings (FR-37.2). */
export const SmsMessages = {
  OpenTexts: 'Text messages',
  Back: 'Settings',
  Title: 'Text messages',
  Description: 'Text employees about decisions on their requests and their pay, check that texts work, and see every text sent.',
  Sending: 'Sending',
  Sent: 'Sent texts',

  SwitchTitle: 'Text message notifications',
  On: 'On',
  Off: 'Off',
  SwitchOn: 'Decisions on an employee’s own requests (leave, expense claims, attendance corrections, shift swaps, leave encashment), a pay rise and a new payslip are also texted to the mobile number on their employee record.',
  SwitchOff: 'Nothing is texted. Turn on “Text message notifications” under Notifications in the company settings.',
  OpenSettings: 'Company settings',
  Reach: (withNumber: number, total: number) =>
    `${withNumber.toLocaleString('en-IN')} of ${total.toLocaleString('en-IN')} active ${total === 1 ? 'employee has' : 'employees have'} a mobile number.`,
  ReachHint: 'A 10-digit number is taken as an Indian number (+91); write other countries’ numbers with + and the country code.',
  DeliveryTitle: 'Delivery',
  Delivery: (d: string) =>
    d === 'Http' ? 'Texts are handed to the text message service this Workora is set up with.'
      : d === 'Folder' ? 'Texts are written to a folder on the server, for testing. Nobody receives them.'
        : 'No text message service is set up, so texts are only noted in the server log. Nobody receives them. Ask whoever runs Workora to set one up (Sms:Delivery).',

  TestTitle: 'Send a test text',
  TestIntro: 'Sends a short test text to a mobile number, so you can check that texts arrive.',
  Number: 'Mobile number',
  NumberPlaceholder: '98765 43210',
  SendTest: 'Send test text',
  TestFailed: 'The test text could not be sent.',

  Status: 'Status',
  AnyStatus: 'Any status',
  Search: 'Search',
  SearchPlaceholder: 'Number, name or subject',
  Queued: 'Queued',
  To: 'To',
  About: 'About',
  Attempts: 'Tries',
  NextTry: (at: string) => `Next try ${at}`,
  SentOn: (at: string) => `Sent ${at}`,
  Retry: 'Send again',
  RetryFailed: 'The text could not be sent again.',
  NoTexts: 'No texts yet',
  Total: (n: number) => `${n.toLocaleString('en-IN')} ${n === 1 ? 'text' : 'texts'}`,
  BodiesNote: 'The words of a text are deleted once it is sent. Sent and failed texts are kept for 90 days.',
} as const;

export const kindLabels: Record<number, string> = { 1: 'Notification', 2: 'Test' };

export const statusLabels: Record<number, string> = { 1: 'Waiting', 2: 'Sent', 3: 'Failed' };
