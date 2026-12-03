/** User-facing common messages: toasts and form validation. */
export const CommonMessages = {
  ThisModuleIsNotPart: 'This module is not part of the plan',
  SubscriptionHasEnded: 'The subscription has ended',
  OrganizationIsReadOnlyUntil: 'The organization is read-only until the subscription is renewed.',
  ThisOrganizationIsSuspended: 'This organization is suspended',
  SupportAccessIsReadOnly: 'Support access is read-only',
  SensitiveDataIsHiddenIn: 'Sensitive data is hidden in support access',
  ThatCompanyIsNotPart: 'That company is not part of this organization',
  YouDontHaveAccessTo: "You don't have access to this action",
  TooManyRequests: 'Too many requests',
  PleaseWaitMomentAndTry: 'Please wait a moment and try again.',
  SomethingWentWrongOnOur: 'Something went wrong on our side',
  Reference: (correlationId: string) => `Reference: ${correlationId}`,
  CannotReachServer: 'Cannot reach the server',
  CheckYourConnectionAndTry: 'Check your connection and try again.',
  WorkoraAPIIsNotReachable: 'The Workora API is not reachable.',
} as const;

/** User-facing auth messages: toasts and form validation. */
export const AuthMessages = {
  AddDigit: 'Add a digit',
  AddLowerCaseLetter: 'Add a lower-case letter',
  AddUpperCaseLetter: 'Add an upper-case letter',
  AtLeast8Characters: 'At least 8 characters',
  EnterValidEmail: 'Enter a valid email',
  EnterYourPassword: 'Enter your password',
  PasswordsDoNotMatch: 'Passwords do not match',
} as const;
