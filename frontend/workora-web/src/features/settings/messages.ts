/** User-facing company settings texts. */
export const SettingMessages = {
  Title: 'Settings',
  Description: 'Limits and rates for this company. Each starts at the usual value; change one only when the company works differently.',
  Save: 'Save changes',
  Discard: 'Discard',
  Reset: 'Use the usual value',
  Saved: 'Settings saved.',
  NothingChanged: 'Nothing to save.',
  LoadFailed: 'The settings could not be loaded.',
  ReadOnly: 'You can see these settings. Only the organization owner can change them.',
  Usual: (text: string) => `Usual: ${text}`,
  Changed: 'Changed',
  Range: (min: string, max: string) => `From ${min} to ${max}`,
  EnterValue: 'Enter a value.',
  WholeNumber: 'Enter a whole number.',
  OutOfRange: (min: string, max: string) => `Enter a value from ${min} to ${max}.`,
  FixErrors: 'Check the values marked below.',
} as const;
