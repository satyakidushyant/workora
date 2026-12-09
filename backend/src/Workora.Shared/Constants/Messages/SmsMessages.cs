namespace Workora.Shared.Constants.Messages;

/// <summary>Messages of text messages (FR-37.2).</summary>
public static class SmsMessages
{
    public const string NoCompany = "Choose a company first.";

    public const string NumberRequired = "Enter a mobile number.";

    public const string NumberInvalid = "Enter a valid mobile number, such as 98765 43210 or +44 7700 900123.";

    public const string TestQueuedFormat = "A test text is on its way to {0}.";

    public const string NotFound = "Text message not found.";

    public const string Retried = "The text will be sent again.";

    public const string CannotRetry = "Only a text that failed can be sent again.";

    public const string StatusInvalid = "Choose a valid status.";

    public const string PageInvalid = "Choose a valid page.";

    public const string SearchTooLong = "The search must be at most 100 characters.";

    public const string TestTitle = "Test text";

    public const string TestBodyFormat = "This is a test text from {0} on Workora. Text messages work.";
}
