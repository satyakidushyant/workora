/** User-facing organization messages: toasts and form validation. */
export const OrganizationMessages = {
  EnterCompanyName: 'Enter the company name',
  LettersDigitsAndOnly: 'Letters, digits, - and _ only',
  AtLeast2Characters: 'At least 2 characters',
  SwitchedTo: (name: string) => `Switched to ${name}`,
  CouldNotSwitchCompany: 'Could not switch company',
  YouMayNoLongerHave: 'You may no longer have access to it.',
  CompanyAdded: 'Company added',
  SwitchToItFromCompany: 'Switch to it from the company menu at the top.',
} as const;
