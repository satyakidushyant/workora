namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for leave encashment.</summary>
public static class LeaveEncashmentMessages
{
    public const string Listed = "Leave encashments retrieved.";
    public const string OptionsListed = "Leave that can be encashed retrieved.";
    public const string Asked = "Encashment requested. HR will review it.";
    public const string Approved = "Encashment approved. It will be paid with the next payroll.";
    public const string Rejected = "Encashment rejected.";
    public const string Cancelled = "Encashment request withdrawn.";
    public const string NotFound = "Encashment request not found.";
    public const string NoCompany = "Choose a company first.";
    public const string OnlyEmployeesCanAsk = "Only an employee can ask to encash their leave.";
    public const string YouHaveLeft = "You have left the company.";
    public const string ChooseLeaveType = "Choose a leave type.";
    public const string ThisLeaveCannotBeEncashed = "This leave type cannot be encashed.";
    public const string EnterDays = "Enter the days to encash.";
    public const string UseWholeOrHalfDays = "Use whole or half days.";
    public const string AlreadyWaitingForThisLeave = "You already have an encashment of this leave waiting for HR.";
    public const string AtMostThisYearFormat = "You can encash at most {0:0.##} more day(s) of this leave this year.";
    public const string MustKeepFormat = "You have {0:0.##} day(s) available and must keep {1:0.##}; you can encash at most {2:0.##}.";
    public const string NoLongerEnoughBalanceFormat = "The employee now has {0:0.##} day(s) and must keep {1:0.##}; reject this request instead.";
    public const string ReasonTooLong = "Keep the reason under 500 characters.";
    public const string NoteTooLong = "Keep the note under 500 characters.";
    public const string NotWaiting = "This request is no longer waiting for a decision.";
    public const string NotYours = "You cannot decide your own encashment.";
    public const string OnlyTheRequesterCanWithdraw = "Only the employee who asked can withdraw it.";
    public const string EnterMaxDays = "Enter how many days can be encashed in a year (more than 0).";
    public const string MaxDaysTooHigh = "At most 365 days can be encashed in a year.";
    public const string MinBalanceCannotBeNegative = "The balance to keep cannot be negative.";
}
