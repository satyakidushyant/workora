namespace Workora.Shared.Constants.Messages;

/// <summary>Salary revision messages.</summary>
public static class SalaryRevisionMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string Listed = "Salary revisions retrieved.";
    public const string OptionsListed = "Employees and salary structures retrieved.";
    public const string NotFound = "Salary revision not found.";
    public const string EmployeeNotFound = "Employee not found.";
    public const string Proposed = "Salary revision proposed.";
    public const string ProposedToFinance = "Salary revision proposed and sent to finance.";
    public const string Forwarded = "Salary revision sent to finance.";
    public const string Approved = "Salary revision approved. The new salary applies from its date.";
    public const string Rejected = "Salary revision rejected.";
    public const string Cancelled = "Salary revision withdrawn.";
    public const string NotYourReport = "You can propose a revision only for your direct reports.";
    public const string NotYourOwn = "You cannot propose or decide on your own salary.";
    public const string NotWaitingForHr = "This revision is not waiting for HR.";
    public const string NotWaitingForFinance = "This revision is not waiting for finance.";
    public const string NotPending = "This revision is already decided.";
    public const string OnlyProposer = "Only the person who proposed it can withdraw it.";
    public const string CannotDecide = "You cannot decide on this revision.";
    public const string SalaryChanged = "The salary changed since this revision was proposed. Reject it and propose a new one.";
    public const string ChooseEmployee = "Choose an employee.";
    public const string ChooseKind = "Choose a percentage or an amount.";
    public const string EnterChange = "Enter the change.";
    public const string PercentRangeFormat = "Enter a percentage from {0} to {1}.";
    public const string EnterReason = "Say why the salary changes.";
    public const string EnterRejectionReason = "Say why it is rejected.";
    public const string ReasonTooLongFormat = "Use at most {0} characters.";
    public const string ChooseDate = "Choose the date it applies from.";
    public const string StructureNotFound = "Choose a salary structure of this company.";
    public const string HasLeftFormat = "{0} has left the company.";
    public const string BeforeJoiningFormat = "The revision cannot apply before {0} joined on {1}.";
    public const string TooFarAheadFormat = "Choose a date within {0} days from today.";
    public const string PayrollPaidFormat = "Payroll for {0} is already approved, and only a raise can start in a paid month. Choose a date from {1}.";
    public const string TooFarBackFormat = "Arrears are paid for at most {0} months back. Choose a date from {1}.";
    public const string ApprovedWithArrearsFormat = "Salary revision approved. Arrears of \u20b9{0} for {1} are paid with the next payroll.";
    public const string AlreadyOpenFormat = "{0} already has a salary revision waiting for a decision.";
    public const string NoSalaryFormat = "{0} has no salary on {1}. Assign a salary first.";
    public const string LaterSalaryFormat = "A salary of {0} already starts on or after {1}. Choose a later date.";
    public const string NewSalaryRangeFormat = "The new monthly basic must be above 0 and below {0}.";
    public const string NoChange = "This does not change the salary.";
}
