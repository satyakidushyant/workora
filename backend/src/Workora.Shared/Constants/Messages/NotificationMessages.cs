namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for notifications, and the text of the notifications themselves.</summary>
public static class NotificationMessages
{
    public const string MarkedRead = "Notification marked as read.";
    public const string AllNotificationsMarkedRead = "All notifications marked as read.";
    public const string NotFound = "Notification not found.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string PageSizeTooLarge = "Ask for at most 50 notifications at a time.";

    public const string LeaveFallbackName = "leave";

    // Leave. {0} employee, {1} leave type, {2} first day, {3} last day, {4} days.
    public const string LeaveAppliedTitle = "Leave request to review";
    public const string LeaveAppliedFormat = "{0} asked for {1} from {2} to {3} ({4} days).";
    public const string LeaveWaitingHrTitle = "Leave request waiting for HR";
    public const string LeaveWaitingHrFormat = "{0}'s {1} from {2} to {3} was approved by the manager and now needs HR approval.";
    public const string LeaveApprovedTitle = "Leave approved";
    public const string LeaveApprovedFormat = "Your {0} from {1} to {2} was approved.";
    public const string LeaveManagerApprovedTitle = "Leave approved by your manager";
    public const string LeaveManagerApprovedFormat = "Your {0} from {1} to {2} was approved by your manager and is now with HR.";
    public const string LeaveRejectedTitle = "Leave not approved";
    public const string LeaveRejectedFormat = "Your {0} from {1} to {2} was not approved.";
    public const string LeaveRejectedWithReasonFormat = "Your {0} from {1} to {2} was not approved: {3}";

    // Payroll. {0} month and year.
    public const string PayslipReadyTitle = "Payslip ready";
    public const string PayslipReadyFormat = "Your salary for {0} has been paid. Your payslip is ready to view.";

    // Expenses. {0} amount, {1} expense date.
    public const string ExpenseManagerApprovedTitle = "Expense claim approved by your manager";
    public const string ExpenseManagerApprovedFormat = "Your claim of \u20b9{0} for {1} was approved by your manager and is now with finance.";
    public const string ExpenseApprovedTitle = "Expense claim approved";
    public const string ExpenseApprovedFormat = "Your claim of \u20b9{0} for {1} was approved and will be paid with your salary.";
    public const string ExpenseRejectedTitle = "Expense claim not approved";
    public const string ExpenseRejectedFormat = "Your claim of \u20b9{0} for {1} was not approved: {2}";

    // Tasks. {0} who gave it, {1} task title, {2} due date.
    public const string TaskAssignedTitle = "New task for you";
    public const string TaskAssignedFormat = "{0} gave you \"{1}\", due {2}.";

    // Helpdesk. {0} ticket number, {1} subject.
    public const string TicketAssignedTitle = "Ticket assigned to you";
    public const string TicketAssignedFormat = "{0}: {1}";
    public const string TicketResolvedTitle = "Your ticket was resolved";
    public const string TicketResolvedFormat = "{0}: {1}. If it is not fixed you can reopen it.";

    // Documents. {0} document title.
    public const string DocumentVerifiedTitle = "Document verified";
    public const string DocumentVerifiedFormat = "HR verified your document \"{0}\".";
    public const string DocumentRejectedTitle = "Document not accepted";
    public const string DocumentRejectedFormat = "HR did not accept your document \"{0}\": {1}";

    // Company moves. {0} company, {1} date.
    public const string LoanPaidOffTitle = "Your loan is closed";
    public const string LoanPaidOffFormat = "The {0} left on your loan was paid off on {1}. No more instalments will be deducted from your salary.";
    public const string LoanWrittenOffTitle = "Your loan is closed";
    public const string LoanWrittenOffFormat = "The {0} left on your loan was waived on {1}. No more instalments will be deducted from your salary.";
    public const string CompanyMovedTitle = "You have moved company";
    public const string CompanyMovedFormat = "You work for {0} from {1}. Your new employee code is on your profile.";

    // Exits. {0} employee, {1} last working day, {2} reason or note.
    public const string ResignationReceivedTitle = "Resignation received";
    public const string ResignationReceivedFormat = "{0} resigned and asks for {1} as the last working day.";
    public const string ResignationAcceptedTitle = "Resignation accepted";
    public const string ResignationAcceptedFormat = "Your last working day is {1}.";
    public const string ExitWithdrawnTitle = "Exit withdrawn";
    public const string ExitWithdrawnFormat = "Your exit was withdrawn: {2}";

    // Salary revisions. {0} employee, {1} current salary, {2} new salary, {3} date it applies from.
    public const string SalaryRevisionToReviewTitle = "Salary revision to review";
    public const string SalaryRevisionToReviewFormat = "{0}: \u20b9{1} to \u20b9{2} from {3}.";
    public const string SalaryRevisionApprovedTitle = "Salary revision approved";
    public const string SalaryRevisionApprovedFormat = "{0}: \u20b9{1} to \u20b9{2} from {3}.";
    public const string SalaryRevisedTitle = "Your salary is revised";
    public const string SalaryRevisedFormat = "Your monthly basic salary is \u20b9{0} from {1}.";
    public const string SalaryRevisionRejectedTitle = "Salary revision not approved";
    public const string SalaryRevisionRejectedFormat = "{0}: {1}";
    public const string SalaryArrearsTitle = "Salary arrears";
    // {0} amount, {1} the months.
    public const string SalaryArrearsFormat = "\u20b9{0} of arrears for {1} is paid with your next salary.";
    public const string CorrectionRequestedTitle = "Attendance correction to review";
    public const string CorrectionRequestedFormat = "{0} asked to correct their attendance for {1}.";
    public const string CorrectionWaitingHrTitle = "Attendance correction waiting for HR";
    public const string CorrectionWaitingHrFormat = "{0}'s correction for {1} was approved by their manager and needs HR approval.";
    public const string CorrectionManagerApprovedTitle = "Correction approved by your manager";
    public const string CorrectionManagerApprovedFormat = "Your attendance correction for {0} was approved by your manager and is now with HR.";
    public const string CorrectionApprovedTitle = "Attendance corrected";
    public const string CorrectionApprovedFormat = "Your attendance for {0} was corrected as you asked.";
    public const string CorrectionRejectedTitle = "Attendance correction not approved";
    public const string CorrectionRejectedFormat = "Your attendance correction for {0} was not approved.";
    public const string CorrectionRejectedWithReasonFormat = "Your attendance correction for {0} was not approved: {1}";
    public const string TaxProofRejectedTitle = "Tax proof not accepted";
    public const string TaxProofRejectedFormat = "Finance did not accept your {0} proof of {1}: {2}";
    public const string TaxDeclarationReopenedTitle = "Tax declaration reopened";
    public const string TaxDeclarationReopenedFormat = "Your tax declaration for {0} can be changed again. Check it and submit it.";
    public const string ShiftSwapAskedTitle = "Shift swap request";
    public const string ShiftSwapAskedFormat = "{0} asked to swap shifts with you on {1}.";
    public const string ShiftSwapAcceptedTitle = "Shift swap accepted";
    public const string ShiftSwapAcceptedFormat = "{0} accepted your swap for {1}. It now waits for HR.";
    public const string ShiftSwapDeclinedTitle = "Shift swap declined";
    public const string ShiftSwapDeclinedFormat = "{0} declined your swap for {1}.";
    public const string ShiftSwapWaitingHrTitle = "Shift swap to approve";
    public const string ShiftSwapWaitingHrFormat = "{0} and {1} want to swap shifts on {2}.";
    public const string ShiftSwapApprovedTitle = "Shift swap approved";
    public const string ShiftSwapApprovedFormat = "Your shift swap for {0} is approved and the roster is updated.";
    public const string ShiftSwapRejectedTitle = "Shift swap not approved";
    public const string ShiftSwapRejectedFormat = "Your shift swap for {0} was not approved.";
    public const string ShiftSwapRejectedWithReasonFormat = "Your shift swap for {0} was not approved: {1}";
    public const string ShiftSwapCancelledTitle = "Shift swap withdrawn";
    public const string ShiftSwapCancelledFormat = "{0} withdrew the shift swap for {1}.";

    // Leave encashment. {0} employee, {1} days, {2} leave type, {3} note.
    public const string EncashmentAskedTitle = "Leave encashment to review";
    public const string EncashmentAskedFormat = "{0} asked to encash {1} day(s) of {2}.";
    public const string EncashmentApprovedTitle = "Leave encashment approved";
    public const string EncashmentApprovedFormat = "Your request to encash {1} day(s) of {2} was approved. It will be paid with the next payroll.";
    public const string EncashmentRejectedTitle = "Leave encashment not approved";
    public const string EncashmentRejectedFormat = "Your request to encash {1} day(s) of {2} was not approved.";
    public const string EncashmentRejectedWithReasonFormat = "Your request to encash {1} day(s) of {2} was not approved: {3}";

    // Reminders. {0} day; documents: {0} title, {1} expiry date; summary: {0} expiring, {1} expired.
    public const string MissedCheckOutTitle = "Check-out missing";
    public const string MissedCheckOutFormat = "You checked in on {0} but did not check out. Ask for an attendance correction so the day counts.";
    public const string NoAttendanceTitle = "No attendance recorded";
    public const string NoAttendanceFormat = "No attendance was recorded for you on {0}, a working day. Ask for an attendance correction if you worked, or apply for leave.";
    public const string DocumentExpiringTitle = "Document expiring";
    public const string DocumentExpiringFormat = "Your document \"{0}\" expires on {1}. Upload the renewed one on My documents.";
    public const string DocumentExpiresTodayFormat = "Your document \"{0}\" expires today ({1}). Upload the renewed one on My documents.";
    public const string DocumentExpiredTitle = "Document expired";
    public const string DocumentExpiredFormat = "Your document \"{0}\" expired on {1}. Upload the renewed one on My documents.";
    public const string DocumentsSummaryTitle = "Documents to renew";
    public const string DocumentsSummaryFormat = "{0} document(s) expire within 30 days and {1} expired in the last 30 days.";

    // Running the reminders now.
    public const string RemindersSentFormat = "Reminders sent: {0} missed punch(es), {1} expiring document(s), {2} HR summary(ies).";
    public const string NoActiveCompany = "Choose a company first.";

    // Sign-in alerts.
    public const string OfferAcceptedTitle = "Offer accepted";
    public const string OfferAcceptedFormat = "{0} accepted the offer for {1}, joining on {2}.";
    public const string OfferDeclinedTitle = "Offer declined";
    public const string OfferDeclinedFormat = "{0} declined the offer for {1}.";
    public const string OfferDeclinedWithReasonFormat = "{0} declined the offer for {1}. Reason: {2}";
    public const string AccountLockedTitle = "Account locked after wrong passwords";
    public const string AccountLockedFormat = "{0} ({1}) is locked until {2} after {3} wrong passwords in a row. The last try came from {4}, {5}.";
}
