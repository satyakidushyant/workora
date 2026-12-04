namespace Workora.Shared.Constants.Messages;

/// <summary>
/// Messages of the documents module.
/// </summary>
public static class DocumentMessages
{
    /// <summary>Unknown document, or one the caller may not see.</summary>
    public const string NotFound = "Document not found.";

    /// <summary>The employee does not exist in this company.</summary>
    public const string EmployeeNotFound = "Employee not found.";

    /// <summary>The caller may not do this.</summary>
    public const string ActionNotAllowed = "You cannot do this.";

    /// <summary>The signed-in user has no employee record.</summary>
    public const string NotLinked = "Your login is not linked to an employee record.";

    /// <summary>Uploaded.</summary>
    public const string Uploaded = "Document uploaded.";

    /// <summary>Details changed.</summary>
    public const string Saved = "Document saved.";

    /// <summary>A new file replaced the old one.</summary>
    public const string FileReplaced = "File replaced.";

    /// <summary>HR checked it.</summary>
    public const string Verified = "Document verified.";

    /// <summary>HR sent it back.</summary>
    public const string Rejected = "Document sent back.";

    /// <summary>Removed.</summary>
    public const string Deleted = "Document deleted.";

    /// <summary>Support users without the sensitive-data permission cannot open files.</summary>
    public const string DocumentFilesAreNotAvailableIn = "Document files are not available in support mode without the sensitive-data permission.";

    /// <summary>Title missing.</summary>
    public const string TitleIsRequired = "Enter a title.";

    /// <summary>Text over its limit.</summary>
    public const string TextTooLong = "This is too long.";

    /// <summary>Unknown category.</summary>
    public const string ChooseCategory = "Choose a category.";

    /// <summary>Expiry before issue.</summary>
    public const string ExpiryBeforeIssue = "The expiry date cannot be before the issue date.";

    /// <summary>Only company documents can be shown to everyone.</summary>
    public const string OnlyCompanyDocumentsShared = "Only company documents can be shown to every employee.";

    /// <summary>Reject without a reason.</summary>
    public const string ReasonIsRequired = "Give a reason.";

    /// <summary>No file sent.</summary>
    public const string FileIsRequired = "Choose a file.";

    /// <summary>Empty file.</summary>
    public const string FileIsEmpty = "The file is empty.";

    /// <summary>File over the size limit.</summary>
    public const string FileTooLarge = "A document can be at most 10 MB.";

    /// <summary>File type not accepted.</summary>
    public const string FileTypeNotAllowed = "Use a PDF, JPG, PNG, WEBP or Word file.";

    /// <summary>Verify or reject in the wrong state.</summary>
    public const string NotWaitingForCheck = "This document is not waiting for a check.";

    /// <summary>Already verified.</summary>
    public const string AlreadyVerified = "This document is already verified.";
}
