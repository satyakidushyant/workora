namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages of financial years.</summary>
public static class FinancialYearMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string NotFound = "Financial year not found.";
    public const string Created = "Financial year added.";
    public const string Updated = "Financial year saved.";
    public const string Deleted = "Financial year removed.";
    public const string MadeCurrent = "Financial year is now the current one.";
    public const string ClosedOk = "Financial year closed.";
    public const string Reopened = "Financial year reopened.";
    public const string NameTooLong = "Name can be at most 50 characters.";
    public const string NameTakenFormat = "{0} already exists.";
    public const string StartFirstOfMonth = "The year must start on the 1st of a month.";
    public const string EndLastOfMonth = "The year must end on the last day of a month.";
    public const string EndAfterStart = "The end date must be after the start date.";
    public const string TooLong = "A financial year can be at most 15 months.";
    public const string OverlapFormat = "These dates overlap {0}.";
    public const string IsClosed = "This financial year is closed. Reopen it to change it.";
    public const string AlreadyClosed = "This financial year is already closed.";
    public const string NotClosed = "This financial year is not closed.";
    public const string NotEnded = "A financial year can be closed only after its last day.";
    public const string EarlierOpenFormat = "Close {0} first; years are closed in order.";
    public const string NextNeeded = "Add the next financial year before closing the current one; it becomes the current year.";

    /// <summary>Payroll of a month in the year still waits; {0} is the month.</summary>
    public const string PayrollWaitingFormat = "Payroll for {0:MMMM yyyy} is not approved yet. Approve or cancel it before closing the year.";
    public const string LaterClosedFormat = "Reopen {0} first; years are reopened newest first.";
    public const string CurrentCannotBeDeleted = "The current financial year cannot be removed. Make another year current first.";
    public const string ClosedCannotBeDeleted = "A closed financial year cannot be removed.";
    public const string ValidIdRequired = "Valid financial year ID is required.";
}
