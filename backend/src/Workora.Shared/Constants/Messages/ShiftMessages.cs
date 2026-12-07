namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for shift.</summary>
public static class ShiftMessages
{
    public const string Created = "Shift template created successfully.";
    public const string Updated = "Shift template updated successfully.";
    public const string Deleted = "Shift template deleted successfully.";
    public const string Assigned = "Shift assigned to employee successfully.";
    public const string Unassigned = "Shift unassigned successfully.";
    public const string NotFound = "Shift template not found.";
    public const string CodeAlreadyExists = "A shift with this code already exists for the company.";
    public const string NoActiveAssignment = "No active shift assignment found for this employee.";
    public const string SwapInvalidAssignments = "Active shift assignments not found for one or both target employees.";
    public const string Swapped = "Employee shift assignments swapped successfully.";
    public const string RosterAssigned = "Rotational shift assigned to employees successfully.";
    public const string RosterRetrieved = "Monthly shift roster schedule retrieved successfully.";
    public const string HasLeftCompanyFormat = "{0} has left the company.";
    public const string WorksForAnotherCompanyThanThisFormat = "{0} works for another company than this shift.";
    public const string JoinsOnStartShiftOnOrFormat = "{0} joins on {1:yyyy-MM-dd}. Start the shift on or after that day.";
    public const string ShiftCannotStartAndEndAt = "The shift cannot start and end at the same time.";
    public const string ShiftThatEndsNextDayMust = "A shift that ends the next day must end earlier than it starts (for example 22:00 to 06:00).";
    public const string EndTimeIsBeforeStartTime = "The end time is before the start time. Tick \"Ends the next day\" for a night shift.";
    public const string GracePeriodMustBeBetween0 = "Grace period must be between 0 and 240 minutes.";
    public const string BreakCannotBeNegative = "The break cannot be negative.";
    public const string BreakMustBeShorterThanShift = "The break must be shorter than the shift.";
    public const string ChooseBranchOfThisCompany = "Choose a branch of this company.";
    public const string ChooseValidMonth = "Choose a valid month.";
    public const string ChooseCompany = "Choose a company.";
    public const string BothEmployeesAlreadyWorkSameShift = "Both employees already work the same shift.";
    public const string AtLeastOneEmployeeIDIs = "At least one employee ID is required.";
    public const string ValidShiftIDIsRequired = "Valid shift ID is required.";
    public const string AssignAtMost500EmployeesAt = "Assign at most 500 employees at a time.";
    public const string EndDateCannotBeBeforeStart = "The end date cannot be before the start date.";
    public const string ValidEmployeeIDIsRequired = "Valid employee ID is required.";
    public const string ValidCompanyIDIsRequired = "Valid company ID is required.";
    public const string ShiftNameIsRequired = "Shift name is required.";
    public const string ShiftCodeIsRequired = "Shift code is required.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string ValidEmployee1IDIsRequired = "Valid Employee 1 ID is required.";
    public const string ValidEmployee2IDIsRequired = "Valid Employee 2 ID is required.";
    public const string ChooseTwoDifferentEmployees = "Choose two different employees.";
    public const string HalfDayHoursOutOfRange = "Half-day hours must be more than 0 and shorter than the shift.";
    public const string FullDayHoursOutOfRange = "Full-day hours must be more than 0 and no longer than the shift.";
    public const string HalfDayMustBeBelowFullDay = "Half-day hours must be fewer than full-day hours.";
}
