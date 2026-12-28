using System.Globalization;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using M = Workora.Shared.Constants.Messages.NotificationMessages;

namespace Workora.Application.Features.Notifications.Common;

/// <summary>The notifications other modules send: their words, kind and link.</summary>
public static class NotificationTexts
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private static string Day(DateOnly d) => d.ToString(NotificationLimits.DateFormat, Invariant);

    private static string Money(decimal amount) => amount.ToString("N2", Invariant);

    /// <summary>Marks a notification as one that is also texted: a decision on the employee's own request, or their pay.</summary>
    private static NotificationContent Texted(NotificationContent content) => content with { Text = true };

    private static string LeaveName(string? leaveType) => string.IsNullOrWhiteSpace(leaveType) ? M.LeaveFallbackName : leaveType.Trim();

    /// <summary>To the approvers: an employee asked for leave.</summary>
    public static NotificationContent LeaveApplied(string employee, string? leaveType, DateOnly start, DateOnly end, decimal days) =>
        new(M.LeaveAppliedTitle, string.Format(Invariant, M.LeaveAppliedFormat, employee, LeaveName(leaveType), Day(start), Day(end), days.ToString("0.#", Invariant)),
            NotificationType.Info, NotificationLimits.LeaveApprovalsUrl);

    /// <summary>To HR: the manager approved and the leave type needs HR as well.</summary>
    public static NotificationContent LeaveWaitingHr(string employee, string? leaveType, DateOnly start, DateOnly end) =>
        new(M.LeaveWaitingHrTitle, string.Format(Invariant, M.LeaveWaitingHrFormat, employee, LeaveName(leaveType), Day(start), Day(end)),
            NotificationType.Info, NotificationLimits.LeaveApprovalsUrl);

    /// <summary>To the employee: the leave is approved, or the manager approved and HR is next.</summary>
    public static NotificationContent LeaveApproved(string? leaveType, DateOnly start, DateOnly end, bool final) => final
        ? Texted(new(M.LeaveApprovedTitle, string.Format(Invariant, M.LeaveApprovedFormat, LeaveName(leaveType), Day(start), Day(end)),
            NotificationType.Success, NotificationLimits.MyLeaveUrl))
        : new(M.LeaveManagerApprovedTitle, string.Format(Invariant, M.LeaveManagerApprovedFormat, LeaveName(leaveType), Day(start), Day(end)),
            NotificationType.Info, NotificationLimits.MyLeaveUrl);

    /// <summary>To the employee: the leave was not approved.</summary>
    public static NotificationContent LeaveRejected(string? leaveType, DateOnly start, DateOnly end, string? reason) =>
        Texted(new(M.LeaveRejectedTitle, string.IsNullOrWhiteSpace(reason)
                ? string.Format(Invariant, M.LeaveRejectedFormat, LeaveName(leaveType), Day(start), Day(end))
                : string.Format(Invariant, M.LeaveRejectedWithReasonFormat, LeaveName(leaveType), Day(start), Day(end), reason.Trim()),
            NotificationType.Warning, NotificationLimits.MyLeaveUrl));

    /// <summary>To each employee paid in a run.</summary>
    /// <summary>To an employee whose working day has a check-in but no check-out.</summary>
    public static NotificationContent MissedCheckOut(DateOnly day) =>
        new(M.MissedCheckOutTitle, string.Format(Invariant, M.MissedCheckOutFormat, Day(day)), NotificationType.Warning, NotificationLimits.MyAttendanceUrl);

    /// <summary>To an employee with no attendance on a working day.</summary>
    public static NotificationContent NoAttendance(DateOnly day) =>
        new(M.NoAttendanceTitle, string.Format(Invariant, M.NoAttendanceFormat, Day(day)), NotificationType.Warning, NotificationLimits.MyAttendanceUrl);

    /// <summary>To an employee whose document expires soon, today, or expired.</summary>
    public static NotificationContent DocumentExpiry(string title, DateOnly expiry, bool expired, bool today) => expired
        ? new(M.DocumentExpiredTitle, string.Format(Invariant, M.DocumentExpiredFormat, title, Day(expiry)), NotificationType.Warning, NotificationLimits.MyDocumentsUrl)
        : new(M.DocumentExpiringTitle, string.Format(Invariant, today ? M.DocumentExpiresTodayFormat : M.DocumentExpiringFormat, title, Day(expiry)),
            NotificationType.Warning, NotificationLimits.MyDocumentsUrl);

    /// <summary>To HR: how many of the company's documents expire within 30 days and how many expired in the last 30 days.</summary>
    public static NotificationContent DocumentsSummary(int expiring, int expired) =>
        new(M.DocumentsSummaryTitle, string.Format(Invariant, M.DocumentsSummaryFormat, expiring, expired), NotificationType.Info, NotificationLimits.ExpiringDocumentsUrl);

    public static NotificationContent PayslipReady(int month, int year) =>
        Texted(new(M.PayslipReadyTitle, string.Format(Invariant, M.PayslipReadyFormat, new DateOnly(year, month, 1).ToString(NotificationLimits.MonthFormat, Invariant)),
            NotificationType.Success, NotificationLimits.MyPayslipsUrl));

    /// <summary>To the claimant: the manager approved and finance is next.</summary>
    public static NotificationContent ExpenseManagerApproved(decimal amount, DateOnly date) =>
        new(M.ExpenseManagerApprovedTitle, string.Format(Invariant, M.ExpenseManagerApprovedFormat, Money(amount), Day(date)),
            NotificationType.Info, NotificationLimits.MyExpensesUrl);

    /// <summary>To the claimant: finance approved the claim.</summary>
    public static NotificationContent ExpenseApproved(decimal amount, DateOnly date) =>
        Texted(new(M.ExpenseApprovedTitle, string.Format(Invariant, M.ExpenseApprovedFormat, Money(amount), Day(date)),
            NotificationType.Success, NotificationLimits.MyExpensesUrl));

    /// <summary>To the claimant: the claim was rejected.</summary>
    public static NotificationContent ExpenseRejected(decimal amount, DateOnly date, string reason) =>
        Texted(new(M.ExpenseRejectedTitle, string.Format(Invariant, M.ExpenseRejectedFormat, Money(amount), Day(date), reason.Trim()),
            NotificationType.Warning, NotificationLimits.MyExpensesUrl));

    /// <summary>To the employee: their loan was closed early.</summary>
    public static NotificationContent LoanSettled(bool paidOff, decimal amount, DateOnly on) => paidOff
        ? new(M.LoanPaidOffTitle, string.Format(Invariant, M.LoanPaidOffFormat, Money(amount), Day(on)), NotificationType.Success, NotificationLimits.MyLoansUrl)
        : new(M.LoanWrittenOffTitle, string.Format(Invariant, M.LoanWrittenOffFormat, Money(amount), Day(on)), NotificationType.Success, NotificationLimits.MyLoansUrl);

    /// <summary>To the employee: they now work for another company of the organization.</summary>
    public static NotificationContent CompanyMoved(string company, DateOnly from) =>
        new(M.CompanyMovedTitle, string.Format(Invariant, M.CompanyMovedFormat, company, Day(from)), NotificationType.Info, NotificationLimits.MyProfileUrl);

    /// <summary>To HR and the manager: an employee resigned.</summary>
    public static NotificationContent ResignationReceived(string employee, DateOnly lastDay) =>
        new(M.ResignationReceivedTitle, string.Format(Invariant, M.ResignationReceivedFormat, employee, Day(lastDay), string.Empty),
            NotificationType.Info, NotificationLimits.ExitsUrl);

    /// <summary>To the employee: HR accepted the resignation.</summary>
    public static NotificationContent ResignationAccepted(string employee, DateOnly lastDay) =>
        new(M.ResignationAcceptedTitle, string.Format(Invariant, M.ResignationAcceptedFormat, employee, Day(lastDay), string.Empty),
            NotificationType.Info, NotificationLimits.MyExitUrl);

    /// <summary>To the employee: HR withdrew the exit.</summary>
    public static NotificationContent ExitWithdrawn(string employee, string note) =>
        new(M.ExitWithdrawnTitle, string.Format(Invariant, M.ExitWithdrawnFormat, employee, string.Empty, note.Trim()),
            NotificationType.Info, NotificationLimits.MyExitUrl);

    /// <summary>To HR or finance: a salary revision waits for them.</summary>
    public static NotificationContent SalaryRevisionToReview(string employee, decimal current, decimal next, DateOnly from) =>
        new(M.SalaryRevisionToReviewTitle, string.Format(Invariant, M.SalaryRevisionToReviewFormat, employee, Money(current), Money(next), Day(from)),
            NotificationType.Info, NotificationLimits.SalaryRevisionsUrl);

    /// <summary>To the proposer: finance approved the revision.</summary>
    public static NotificationContent SalaryRevisionApproved(string employee, decimal current, decimal next, DateOnly from) =>
        new(M.SalaryRevisionApprovedTitle, string.Format(Invariant, M.SalaryRevisionApprovedFormat, employee, Money(current), Money(next), Day(from)),
            NotificationType.Success, NotificationLimits.SalaryRevisionsUrl);

    /// <summary>To the employee: their salary is revised.</summary>
    public static NotificationContent SalaryRevised(decimal next, DateOnly from) =>
        Texted(new(M.SalaryRevisedTitle, string.Format(Invariant, M.SalaryRevisedFormat, Money(next), Day(from)),
            NotificationType.Success, NotificationLimits.MyPayslipsUrl));

    /// <summary>To the proposer: the revision was rejected.</summary>
    public static NotificationContent SalaryRevisionRejected(string employee, string reason) =>
        new(M.SalaryRevisionRejectedTitle, string.Format(Invariant, M.SalaryRevisionRejectedFormat, employee, reason.Trim()),
            NotificationType.Warning, NotificationLimits.SalaryRevisionsUrl);

    /// <summary>To the employee: arrears for months already paid come with the next salary.</summary>
    public static NotificationContent SalaryArrears(decimal amount, string months) =>
        new(M.SalaryArrearsTitle, string.Format(Invariant, M.SalaryArrearsFormat, Money(amount), months), NotificationType.Success, NotificationLimits.MyPayslipsUrl);

    /// <summary>To the assignee of a new or reassigned task.</summary>
    public static NotificationContent TaskAssigned(string by, string title, DateOnly due, Guid taskId) =>
        new(M.TaskAssignedTitle, string.Format(Invariant, M.TaskAssignedFormat, by, title, Day(due)),
            NotificationType.Info, string.Format(Invariant, NotificationLimits.TaskUrlFormat, taskId));

    /// <summary>To the agent a ticket was given to.</summary>
    public static NotificationContent TicketAssigned(string number, string subject, Guid ticketId) =>
        new(M.TicketAssignedTitle, string.Format(Invariant, M.TicketAssignedFormat, number, subject),
            NotificationType.Info, string.Format(Invariant, NotificationLimits.TicketUrlFormat, ticketId));

    /// <summary>To the employee who raised a ticket that is now resolved.</summary>
    public static NotificationContent TicketResolved(string number, string subject) =>
        new(M.TicketResolvedTitle, string.Format(Invariant, M.TicketResolvedFormat, number, subject),
            NotificationType.Success, NotificationLimits.MyTicketsUrl);

    /// <summary>To the employee whose document HR verified.</summary>
    public static NotificationContent DocumentVerified(string title) =>
        new(M.DocumentVerifiedTitle, string.Format(Invariant, M.DocumentVerifiedFormat, title),
            NotificationType.Success, NotificationLimits.MyDocumentsUrl);

    /// <summary>To the employee whose document HR did not accept.</summary>
    public static NotificationContent DocumentRejected(string title, string reason) =>
        new(M.DocumentRejectedTitle, string.Format(Invariant, M.DocumentRejectedFormat, title, reason.Trim()),
            NotificationType.Warning, NotificationLimits.MyDocumentsUrl);

    /// <summary>To the manager (or the approvers): an employee asked to correct a day.</summary>
    public static NotificationContent CorrectionRequested(string employee, DateOnly day) =>
        new(M.CorrectionRequestedTitle, string.Format(Invariant, M.CorrectionRequestedFormat, employee, Day(day)),
            NotificationType.Info, NotificationLimits.CorrectionsUrl);

    /// <summary>To HR: the manager approved a correction that HR confirms.</summary>
    public static NotificationContent CorrectionWaitingHr(string employee, DateOnly day) =>
        new(M.CorrectionWaitingHrTitle, string.Format(Invariant, M.CorrectionWaitingHrFormat, employee, Day(day)),
            NotificationType.Info, NotificationLimits.CorrectionsUrl);

    /// <summary>To the employee: the manager approved and HR is next.</summary>
    public static NotificationContent CorrectionManagerApproved(DateOnly day) =>
        new(M.CorrectionManagerApprovedTitle, string.Format(Invariant, M.CorrectionManagerApprovedFormat, Day(day)),
            NotificationType.Info, NotificationLimits.MyAttendanceUrl);

    /// <summary>To the employee: the attendance was corrected.</summary>
    public static NotificationContent CorrectionApproved(DateOnly day) =>
        Texted(new(M.CorrectionApprovedTitle, string.Format(Invariant, M.CorrectionApprovedFormat, Day(day)),
            NotificationType.Success, NotificationLimits.MyAttendanceUrl));

    /// <summary>To the employee: the correction was not approved.</summary>
    public static NotificationContent CorrectionRejected(DateOnly day, string? remarks) =>
        Texted(new(M.CorrectionRejectedTitle, string.IsNullOrWhiteSpace(remarks)
                ? string.Format(Invariant, M.CorrectionRejectedFormat, Day(day))
                : string.Format(Invariant, M.CorrectionRejectedWithReasonFormat, Day(day), remarks.Trim()),
            NotificationType.Warning, NotificationLimits.MyAttendanceUrl));

    /// <summary>To the employee: Finance did not accept a tax proof (FR-29.5).</summary>
    public static NotificationContent TaxProofRejected(string section, decimal amount, string comments) =>
        new(M.TaxProofRejectedTitle, string.Format(Invariant, M.TaxProofRejectedFormat, section, Money(amount), comments.Trim()),
            NotificationType.Warning, NotificationLimits.MyTaxUrl);

    /// <summary>To the employee: HR reopened their verified tax declaration.</summary>
    public static NotificationContent TaxDeclarationReopened(int financialYear) =>
        new(M.TaxDeclarationReopenedTitle, string.Format(Invariant, M.TaxDeclarationReopenedFormat, $"{financialYear}-{(financialYear + 1) % 100:D2}"),
            NotificationType.Info, NotificationLimits.MyTaxUrl);

    /// <summary>To the colleague: someone asked to swap shifts.</summary>
    public static NotificationContent ShiftSwapAsked(string requester, DateOnly day) =>
        new(M.ShiftSwapAskedTitle, string.Format(Invariant, M.ShiftSwapAskedFormat, requester, Day(day)),
            NotificationType.Info, NotificationLimits.ShiftSwapsUrl);

    /// <summary>To the requester: the colleague accepted.</summary>
    public static NotificationContent ShiftSwapAccepted(string colleague, DateOnly day) =>
        new(M.ShiftSwapAcceptedTitle, string.Format(Invariant, M.ShiftSwapAcceptedFormat, colleague, Day(day)),
            NotificationType.Info, NotificationLimits.ShiftSwapsUrl);

    /// <summary>To the requester: the colleague declined.</summary>
    public static NotificationContent ShiftSwapDeclined(string colleague, DateOnly day) =>
        new(M.ShiftSwapDeclinedTitle, string.Format(Invariant, M.ShiftSwapDeclinedFormat, colleague, Day(day)),
            NotificationType.Warning, NotificationLimits.ShiftSwapsUrl);

    /// <summary>To HR: a swap both employees agreed waits for approval.</summary>
    public static NotificationContent ShiftSwapWaitingHr(string requester, string colleague, DateOnly day) =>
        new(M.ShiftSwapWaitingHrTitle, string.Format(Invariant, M.ShiftSwapWaitingHrFormat, requester, colleague, Day(day)),
            NotificationType.Info, NotificationLimits.ShiftSwapsUrl);

    /// <summary>To both employees: HR approved.</summary>
    public static NotificationContent ShiftSwapApproved(DateOnly day) =>
        Texted(new(M.ShiftSwapApprovedTitle, string.Format(Invariant, M.ShiftSwapApprovedFormat, Day(day)),
            NotificationType.Success, NotificationLimits.ShiftSwapsUrl));

    /// <summary>To both employees: HR rejected.</summary>
    public static NotificationContent ShiftSwapRejected(DateOnly day, string? note) =>
        Texted(new(M.ShiftSwapRejectedTitle, string.IsNullOrWhiteSpace(note)
                ? string.Format(Invariant, M.ShiftSwapRejectedFormat, Day(day))
                : string.Format(Invariant, M.ShiftSwapRejectedWithReasonFormat, Day(day), note.Trim()),
            NotificationType.Warning, NotificationLimits.ShiftSwapsUrl));

    /// <summary>To the colleague: the requester withdrew.</summary>
    public static NotificationContent ShiftSwapCancelled(string requester, DateOnly day) =>
        new(M.ShiftSwapCancelledTitle, string.Format(Invariant, M.ShiftSwapCancelledFormat, requester, Day(day)),
            NotificationType.Info, NotificationLimits.ShiftSwapsUrl);

    /// <summary>To HR: an employee asked to encash leave.</summary>
    public static NotificationContent EncashmentAsked(string employee, string days, string leaveType) =>
        new(M.EncashmentAskedTitle, string.Format(Invariant, M.EncashmentAskedFormat, employee, days, leaveType),
            NotificationType.Info, NotificationLimits.LeaveEncashmentsUrl);

    /// <summary>To the employee: HR approved their encashment.</summary>
    public static NotificationContent EncashmentApproved(string days, string leaveType) =>
        Texted(new(M.EncashmentApprovedTitle, string.Format(Invariant, M.EncashmentApprovedFormat, null, days, leaveType),
            NotificationType.Success, NotificationLimits.LeaveEncashmentsUrl));

    /// <summary>To the employee: HR rejected their encashment.</summary>
    public static NotificationContent EncashmentRejected(string days, string leaveType, string? note) =>
        Texted(new(M.EncashmentRejectedTitle, string.IsNullOrWhiteSpace(note)
                ? string.Format(Invariant, M.EncashmentRejectedFormat, null, days, leaveType)
                : string.Format(Invariant, M.EncashmentRejectedWithReasonFormat, null, days, leaveType, note.Trim()),
            NotificationType.Warning, NotificationLimits.LeaveEncashmentsUrl));

    /// <summary>To whoever makes offers: the candidate accepted.</summary>
    public static NotificationContent OfferAccepted(string candidate, string position, DateOnly joining, Guid candidateUuid) =>
        new(M.OfferAcceptedTitle, string.Format(Invariant, M.OfferAcceptedFormat, candidate, position, Day(joining)),
            NotificationType.Success, NotificationLimits.CandidateUrl + candidateUuid);

    /// <summary>To whoever makes offers: the candidate declined.</summary>
    public static NotificationContent OfferDeclined(string candidate, string position, string? reason, Guid candidateUuid) =>
        new(M.OfferDeclinedTitle, string.IsNullOrWhiteSpace(reason)
                ? string.Format(Invariant, M.OfferDeclinedFormat, candidate, position)
                : string.Format(Invariant, M.OfferDeclinedWithReasonFormat, candidate, position, reason.Trim()),
            NotificationType.Warning, NotificationLimits.CandidateUrl + candidateUuid);

    /// <summary>To whoever may read the audit log: an account was locked after wrong passwords.</summary>
    public static NotificationContent AccountLocked(string name, string email, string until, int attempts, string ip, string browser) =>
        new(M.AccountLockedTitle, string.Format(Invariant, M.AccountLockedFormat, string.IsNullOrWhiteSpace(name) ? email : name, email, until, attempts, ip, browser),
            NotificationType.Alert, NotificationLimits.AuditSignInsUrl);
}
