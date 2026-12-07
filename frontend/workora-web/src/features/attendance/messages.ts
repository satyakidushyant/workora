/** User-facing attendance messages: toasts and form validation. */
export const AttendanceMessages = {
  EnterTime: 'Enter a time',
  ChooseStatus: 'Choose a status',
  EnterCheckInTime: 'Enter the check-in time',
  MustBeAfterCheckIn: 'Must be after check-in. Tick "next day" for a night shift',
  AttendanceSaved: 'Attendance saved',
  CorrectionApproved: 'Correction approved',
  CorrectionRejected: 'Correction rejected',
  ApproveUpdates: 'The attendance record is updated to the requested times.',
  ApproveMayGoToHr: 'The attendance record is updated to the requested times — after HR approves too, when your company has HR confirm corrections.',
  RejectKeeps: 'The attendance record stays as it is.',
  ManagerNote: (note: string) => `Manager: ${note}`,
  WaitingForMe: 'Waiting for me',
  AllRequests: 'All requests',
  NothingForYou: 'Nothing waiting for you',
  NothingWaiting: 'Nothing waiting for a decision',
  NoRequests: 'No correction requests',
} as const;
