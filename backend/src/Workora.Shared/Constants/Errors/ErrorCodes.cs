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

    /// <summary>Someone else is changing the same payroll period right now (NFR-SEC.6, NFR-PERF.1).</summary>
    public const string PayrollRunBusy = "PAYROLL_RUN_BUSY";

    /// <summary>Someone else saved the record after the caller loaded it (NFR-CONC.1).</summary>
    public const string RecordChanged = "RECORD_CHANGED";

    /// <summary>The endpoint passed its sunset date and no longer works (NFR-SEC.9).</summary>
    public const string EndpointRetired = "ENDPOINT_RETIRED";
}
