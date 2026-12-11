namespace Workora.Shared.Constants.Messages;

/// <summary>
/// User-facing messages of rotating shift rosters.
/// </summary>
public static class ShiftRosterMessages
{
    // Rosters
    public const string ChooseCompany = "Choose a company first.";
    public const string NotFound = "Roster not found.";
    public const string Created = "Roster created.";
    public const string Updated = "Roster updated.";
    public const string Deleted = "Roster deleted.";
    public const string Retrieved = "Rosters retrieved.";
    public const string NameRequired = "Give the roster a name.";
    public const string NameTooLongFormat = "A roster name can be at most {0} characters.";
    public const string DescriptionTooLongFormat = "A description can be at most {0} characters.";
    public const string NameTaken = "Another roster in this company already has this name.";
    public const string DaysRequired = "Set the shift for each day of the cycle.";
    public const string CycleLengthFormat = "A cycle has from {0} to {1} days.";
    public const string NeedsWorkingDay = "Give at least one day of the cycle a shift.";
    public const string ShiftNotAvailable = "Every shift in the roster must be an active shift of this company.";
    public const string DaysInUse = "People have worked this rotation, so its days can't change: their past days off depend on them. Create a new rotation instead.";
    public const string InUseCannotDelete = "People have worked this rotation, so it can't be deleted. You can rename it.";

    // People on a roster
    public const string Assigned = "Roster assigned.";
    public const string EmployeesRetrieved = "People on the roster retrieved.";
    public const string ChooseEmployees = "Choose at least one employee.";
    public const string TooManyEmployeesFormat = "Choose at most {0} employees at a time.";
    public const string EmployeeNotFound = "One or more employees were not found in this company.";
    public const string StartDateRequired = "Choose the start date.";
    public const string StartDateTooEarlyFormat = "The start date can be at most {0} days ago.";
    public const string StartDateTooLateFormat = "The start date can be at most {0} year ahead.";
    public const string StartDayOutOfRangeFormat = "The start day must be from 1 to {0}.";
    public const string AssignmentNotFound = "Roster assignment not found.";
    public const string AssignmentEnded = "Roster ended.";
    public const string AssignmentCancelled = "This roster assignment was cancelled.";
    public const string EndDateRequired = "Choose the end date.";
    public const string EndBeforeStartFormat = "The end date cannot be before {0:yyyy-MM-dd}, the day before the roster starts.";

    // Grid
    public const string ChooseValidMonth = "Choose a valid month and year.";
    public const string GridRetrieved = "Roster grid retrieved.";
}
