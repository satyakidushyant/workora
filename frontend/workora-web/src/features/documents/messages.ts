/** User-facing document messages: toasts and form validation. */
export const DocumentMessages = {
  EnterTitle: 'Enter a title',
  ChooseCategory: 'Choose what it is',
  ChooseEmployee: 'Choose the employee',
  ExpiryBeforeIssue: 'The expiry date cannot be before the issue date',
  ChooseFile: 'Choose a file',
  FileEmpty: 'The file is empty',
  FileTooLarge: 'A document can be at most 10 MB',
  FileType: 'Use a PDF, JPG, PNG, WEBP or Word file',
  GiveReason: 'Say what needs fixing',
  Uploaded: 'Document uploaded',
  HandedIn: 'Document handed in to HR',
  Saved: 'Document saved',
  FileReplaced: 'New file uploaded',
  Verified: 'Document verified',
  Rejected: 'Document sent back',
  Deleted: 'Document deleted',
} as const;
