namespace Workora.Shared.Constants.Messages;

/// <summary>
/// Field errors for a uuid in a request body that names nothing the caller can see (FR-AC.17). An id from another
/// organization or a company the caller may not open gets the same text, so nothing leaks.
/// </summary>
public static class ReferenceMessages
{
    /// <summary>A company uuid that was not found.</summary>
    public const string CompanyNotFound = "That company doesn't exist.";

    /// <summary>A branch uuid that was not found.</summary>
    public const string BranchNotFound = "That branch doesn't exist.";

    /// <summary>One of several branch uuids that was not found.</summary>
    public const string BranchesNotFound = "One or more of those branches don't exist.";

    /// <summary>A department uuid that was not found.</summary>
    public const string DepartmentNotFound = "That department doesn't exist.";

    /// <summary>One of several department uuids that was not found.</summary>
    public const string DepartmentsNotFound = "One or more of those departments don't exist.";

    /// <summary>A designation uuid that was not found.</summary>
    public const string DesignationNotFound = "That designation doesn't exist.";

    /// <summary>A holiday uuid that was not found.</summary>
    public const string HolidayNotFound = "That holiday doesn't exist.";

    /// <summary>A financial year uuid that was not found.</summary>
    public const string FinancialYearNotFound = "That financial year doesn't exist.";

    /// <summary>A shift uuid that was not found.</summary>
    public const string ShiftNotFound = "That shift doesn't exist.";

    /// <summary>A weekly-off policy uuid that was not found.</summary>
    public const string WeeklyOffPolicyNotFound = "That weekly-off policy doesn't exist.";

    /// <summary>An employee uuid that was not found.</summary>
    public const string EmployeeNotFound = "That employee doesn't exist.";

    /// <summary>One of several employee uuids that was not found.</summary>
    public const string EmployeesNotFound = "One or more of those employees don't exist.";

    /// <summary>A role uuid that was not found.</summary>
    public const string RoleNotFound = "That role doesn't exist.";

    /// <summary>One of several role uuids that was not found.</summary>
    public const string RolesNotFound = "One or more of those roles don't exist.";

    /// <summary>One of several permission uuids that was not found.</summary>
    public const string PermissionsNotFound = "One or more of those permissions don't exist.";
}
