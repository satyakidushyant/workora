namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for overtime.</summary>
public static class OvertimeMessages
{
    public const string RequestCreated = "Overtime request created successfully.";
    public const string RequestApproved = "Overtime request approved successfully.";
    public const string RequestRejected = "Overtime request rejected successfully.";
    public const string RequestCancelled = "Overtime request cancelled successfully.";
    public const string RequestNotFound = "Overtime request not found.";
    public const string RequestAlreadyExists = "An overtime request already exists for this employee on this date.";
    public const string OnlyPendingCanBeApproved = "Only pending overtime requests can be approved.";
    public const string OnlyPendingCanBeRejected = "Only pending overtime requests can be rejected.";
    public const string RequestAlreadyClosed = "This overtime request is already closed.";
    public const string ApprovedCannotCancel = "Cannot cancel an approved overtime request. Please contact HR.";
    public const string AskWithinDaysOfOvertimeFormat = "Ask within {0} days of the overtime.";
    public const string OvertimeCanBePlannedAtMostFormat = "Overtime can be planned at most {0} days ahead.";
    public const string ThatIsBeforeYouJoined = "That is before you joined.";
    public const string ThatIsAfterYourLastWorking = "That is after your last working day.";
    public const string CheckDate = "Check the date.";
    public const string YouAlreadyHaveOvertimeOnThis = "You already have overtime on this day.";
    public const string EnterDate = "Enter the date.";
    public const string OvertimeMustBeBetween30Minutes = "Overtime must be between 30 minutes and 12 hours.";
    public const string SayWhatOvertimeIsFor = "Say what the overtime is for.";
    public const string GiveReason = "Give a reason.";
    public const string OvertimeReasonIsRequired = "Overtime reason is required.";
    public const string OnlyPendingOvertimeCanBeApproved = "Only pending overtime can be approved.";
    public const string OnlyPendingOvertimeCanBeRejected = "Only pending overtime can be rejected.";
    public const string OnlyPendingOvertimeCanBeCancelled = "Only pending overtime can be cancelled.";
    public const string ChooseRegisterMonth = "Choose a month from 1 to 12.";
    public const string ChooseRegisterYear = "Choose a year from 2000 to 2100.";
    public const string RegisterGenerated = "Overtime register generated.";
    public const string NoCompanySelected = "Choose a company first.";
    public const string RegisterStatusPaid = "Paid";
    public const string RegisterStatusAwaiting = "Awaiting payroll";
    public const string RegisterTotal = "Total";
}
