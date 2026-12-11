namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for shared request handling.</summary>
public static class CommonMessages
{
    public const string Success = "Operation successful.";
    public const string Created = "Record created successfully.";
    public const string Updated = "Record updated successfully.";
    public const string NotFound = "Record not found.";
    public const string Unauthorized = "Unauthorized access.";
    public const string ValidationFailed = "Validation failed.";
    public const string UnexpectedError = "An unexpected error occurred.";
    public const string CannotDeactivateSoleUser = "Cannot deactivate the sole active user account in the system.";
    public const string CannotDeleteSoleUser = "Cannot delete the sole user account in the system.";
    public const string CannotReviewOwnRequest = "You cannot approve or reject your own request.";
    public const string ThisRecordIsStillInUse = "This record is still in use by other records. Remove or reassign those first.";
    public const string EndpointRetiredFormat = "This API endpoint was retired on {0}.";
    public const string EndpointRetiredUseFormat = "This API endpoint was retired on {0}. Use {1} instead.";
    public const string RecordChangedBySomeoneElse = "Someone else changed this record after you opened it. Reload to see their changes, then make yours again.";
    public const string RecordWithSameCodeOrName = "A record with the same code or name already exists.";
    public const string EntityWasNotFoundFormat = "Entity \"{0}\" ({1}) was not found.";
    public const string OneOrMoreValidationFailuresHave = "One or more validation failures have occurred.";
}
