/** User-facing platform messages: toasts and form validation. */
export const PlatformMessages = {
  EnterOrganizationName: 'Enter the organization name',
  LettersDigitsAndOnly: 'Letters, digits, - and _ only',
  AtLeast2Characters: 'At least 2 characters',
  EnterValidEmail: 'Enter a valid email',
  ChoosePlan: 'Choose a plan',
  EnterOwnerEmail: 'Enter the owner email',
  Required: 'Required',
  DescribeWhyYouNeedAccess: 'Describe why you need access (at least 10 characters)',
  WholeNumber: 'Whole number',
  Organization: (action: string) => `Organization ${action}`,
  SubscriptionUpdated: 'Subscription updated',
  OrganizationCreated: 'Organization created',
  InvitationWasSentTo: (ownerEmail: string) => `An invitation was sent to ${ownerEmail}.`,
  ModuleEnabled: (code: string) => `${code} enabled`,
  ModuleDisabled: (code: string) => `${code} disabled`,
} as const;
