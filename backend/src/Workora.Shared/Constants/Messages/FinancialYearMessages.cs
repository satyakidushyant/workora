namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for financial year.</summary>
public static class FinancialYearMessages
{
    public const string ActiveAlreadyExists = "An active financial year already exists. Please close it first.";
    public const string AlreadyClosed = "This financial year is already closed.";
    public const string ValidFinancialYearIDIsRequired = "Valid financial year ID is required.";
    public const string NameIsRequiredAndCannotExceed = "Name is required and cannot exceed 50 characters.";
    public const string EndDateMustBeAfterStart = "End date must be after start date.";
}
