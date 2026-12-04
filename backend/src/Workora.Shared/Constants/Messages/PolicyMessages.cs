namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for policies.</summary>
public static class PolicyMessages
{
    public const string NotFound = "Policy not found.";
    public const string VersionNotFound = "This version of the policy was not found.";
    public const string ActionNotAllowed = "You cannot do this.";
    public const string NotLinked = "Your login is not linked to an employee record.";
    public const string Created = "Draft policy created.";
    public const string Saved = "Policy saved.";
    public const string DraftSaved = "Draft saved.";
    public const string NewVersionStarted = "New version started as a draft.";
    public const string DraftDiscarded = "Draft discarded.";
    public const string Published = "Policy published.";
    public const string Archived = "Policy archived.";
    public const string Restored = "Policy published again.";
    public const string Deleted = "Policy deleted.";
    public const string FileAttached = "File attached.";
    public const string FileRemoved = "File removed.";
    public const string Acknowledged = "Thanks. Your acknowledgment is recorded.";
    public const string AlreadyAcknowledged = "You have already acknowledged this version.";
    public const string NewerVersion = "A newer version was published. Read it before acknowledging.";
    public const string NoAcknowledgmentNeeded = "This policy does not ask for an acknowledgment.";
    public const string NotPublished = "This policy is not published.";
    public const string NotArchived = "This policy is not archived.";
    public const string NoDraft = "There is no draft to change.";
    public const string DraftExists = "A new version is already being drafted. Publish or discard it first.";
    public const string CannotDiscardFirstDraft = "This is the first version. Delete the policy instead.";
    public const string ArchivedCannotChange = "Publish the policy again before changing it.";
    public const string OnlyNeverPublishedDeleted = "Only a policy that was never published can be deleted. Archive it instead.";
    public const string ContentOrFileRequired = "Write the policy or attach a file before publishing.";
    public const string TitleIsRequired = "Enter a title.";
    public const string TextTooLong = "This is too long.";
    public const string ChooseCategory = "Choose a category.";
    public const string FileIsRequired = "Choose a file.";
    public const string FileIsEmpty = "The file is empty.";
    public const string FileTooLarge = "A policy file can be at most 10 MB.";
    public const string FileTypeNotAllowed = "Use a PDF or Word file.";
}
