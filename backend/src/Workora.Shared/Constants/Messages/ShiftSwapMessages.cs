namespace Workora.Shared.Constants.Messages;

/// <summary>Shift swap messages.</summary>
public static class ShiftSwapMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string NoEmployee = "Only employees can ask for a shift swap.";
    public const string Listed = "Shift swaps retrieved.";
    public const string OptionsListed = "Shifts for the day retrieved.";
    public const string NotFound = "Shift swap not found.";
    public const string Requested = "Swap requested. Your colleague is asked first, then HR.";
    public const string Accepted = "Swap accepted. It now waits for HR.";
    public const string Declined = "Swap declined.";
    public const string Approved = "Shift swap approved. The roster is updated for that day.";
    public const string Rejected = "Shift swap rejected.";
    public const string Cancelled = "Shift swap cancelled.";
    public const string NotAllowed = "You cannot do this with this swap request.";
    public const string ChooseColleague = "Choose a colleague.";
    public const string ChooseDate = "Choose the day.";
    public const string EnterReason = "Give a reason.";
    public const string ReasonTooLongFormat = "Keep the reason to {0} characters.";
    public const string NoteTooLongFormat = "Keep the note to {0} characters.";
    public const string SelfSwap = "Choose someone other than yourself.";
    public const string ColleagueNotFound = "Colleague not found in your company.";
    public const string ColleagueLeftFormat = "{0} has left the company.";
    public const string MustBeAhead = "Choose a day after today.";
    public const string TooFarAheadFormat = "Choose a day within the next {0} days.";
    public const string NoShiftForYouFormat = "You have no shift on {0}.";
    public const string ColleagueNoShiftFormat = "{0} has no shift on {1}.";
    public const string SameShiftFormat = "{0} works the same shift as you on {1}.";
    public const string AlreadyOpenFormat = "A swap for {0} is already waiting for you or your colleague.";
    public const string RosterChanged = "The roster for that day changed after the request. Reject it; they can ask again.";
    public const string DayPassed = "That day has passed. Reject the request instead.";
    public const string NotWithColleague = "This request no longer waits for the colleague.";
    public const string NotWithHr = "This request does not wait for HR.";
    public const string NotOpen = "This request is already decided.";
}
