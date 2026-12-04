namespace Workora.Shared.Constants.Messages;

/// <summary>Resignation and exit messages.</summary>
public static class ExitMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string Listed = "Exits retrieved.";
    public const string Retrieved = "Exit retrieved.";
    public const string NotFound = "Exit not found.";
    public const string EmployeeNotFound = "Employee not found.";
    public const string NoEmployeeRecord = "Your sign-in is not linked to an employee record.";
    public const string Resigned = "Your resignation is sent to HR.";
    public const string ResignationWithdrawn = "Your resignation is withdrawn.";
    public const string Started = "Exit started. Work through the clearance before completing it.";
    public const string Accepted = "Resignation accepted. Work through the clearance before completing it.";
    public const string Withdrawn = "Exit withdrawn. The employee stays.";
    public const string StepUpdated = "Clearance updated.";
    public const string Completed = "Exit completed. The employee has left the company.";
    public const string AlreadyLeftFormat = "{0} has already left the company.";
    public const string AlreadyOpenFormat = "{0} already has an exit in progress.";
    public const string NotOwn = "You cannot handle your own exit.";
    public const string NotWaiting = "This resignation is not waiting to be accepted.";
    public const string NotInClearance = "This exit is not in clearance.";
    public const string NotOpen = "This exit is already completed or withdrawn.";
    public const string OnlyBeforeAccepted = "A resignation can be withdrawn only until HR accepts it. Ask HR.";
    public const string CannotTick = "You cannot tick this step.";
    public const string StepsOpenFormat = "Finish the clearance first: {0} step(s) open.";
    public const string AssetsOutFormat = "{0} asset(s) are still with the employee. Record their return first.";
    public const string NotYetFormat = "The exit can be completed on or after the last working day, {0}.";
    public const string ChooseEmployee = "Choose an employee.";
    public const string ChooseType = "Choose resignation or termination.";
    public const string ChooseDate = "Choose the last working day.";
    public const string EnterReason = "Give a reason.";
    public const string EnterNote = "Say why it is withdrawn.";
    public const string TooLongFormat = "Use at most {0} characters.";
    public const string DateInPast = "The last working day cannot be in the past.";
    public const string BeforeJoiningFormat = "The last working day cannot be before {0} joined on {1}.";
    public const string TooFarAheadFormat = "Choose a last working day within {0} days from today.";
}
