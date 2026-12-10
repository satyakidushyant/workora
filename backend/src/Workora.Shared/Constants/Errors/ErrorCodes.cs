namespace Workora.Shared.Constants.Errors;

/// <summary>Machine-readable error codes returned in <c>ApiResponse.ErrorCode</c>.</summary>
public static class ErrorCodes
{
    /// <summary>A delete or update was refused by a foreign key.</summary>
    public const string RecordInUse = "RECORD_IN_USE";

    /// <summary>A write was refused by a unique index.</summary>
    public const string DuplicateRecord = "DUPLICATE_RECORD";

    /// <summary>Onboarding cannot start: the company's checklist has no items. The portal links to the checklist.</summary>
    public const string OnboardingChecklistEmpty = "ONBOARDING_CHECKLIST_EMPTY";
}
