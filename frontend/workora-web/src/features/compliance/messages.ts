/** User-facing compliance messages: toasts and form validation. */
export const ComplianceMessages = {
  IsAtMost: (label: string, max: string) => `${label} is at most ${max}`,
  CannotBeNegative: 'Cannot be negative',
  BonusRateRange: 'Enter a rate from 8.33 to 20',
  EnterAmount0IfNone: 'Enter an amount (0 if none)',
  SayWhatEmployeeNeedsTo: 'Say what the employee needs to fix',
  DeclarationVerified: 'Declaration verified',
  DeclarationSentBack: 'Declaration sent back',
  StatutoryNumbersSaved: 'Statutory numbers saved',
  DeclarationUpdated: 'Declaration updated',
  DeclarationSubmitted: 'Declaration submitted',
  HRWillVerifyIt: 'HR will verify it.',
  Section80C: 'Section 80C',
  Section80D: 'Section 80D',
  HomeLoanInterest: 'Home loan interest',
  OtherDeductions: 'Other deductions',
} as const;
