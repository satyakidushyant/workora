namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for expense.</summary>
public static class ExpenseMessages
{
    public const string ClaimSubmitted = "Expense claim submitted successfully.";
    public const string ClaimApproved = "Expense claim approved successfully.";
    public const string ClaimRejected = "Expense claim rejected.";
    public const string ClaimWithdrawn = "Claim withdrawn.";
    public const string OnlyPendingClaimCanBeWithdrawn = "Only a claim still waiting for approval can be withdrawn.";
    public const string ClaimNotFound = "Expense claim not found.";
    public const string ReceiptNotFound = "Receipt not found.";
    public const string AttachReceipt = "Attach the receipt: a PDF or image, up to 5 MB.";
    public const string ClaimActionNotAllowed = "You cannot do that with this claim now.";
    public const string CheckDate = "Check the date.";
    public const string ExpenseIsFromBeforeYouJoined = "The expense is from before you joined.";
    public const string GiveReason = "Give a reason.";
    public const string ChooseCategory = "Choose a category.";
    public const string EnterDateOfExpense = "Enter the date of the expense.";
    public const string DateCannotBeInFuture = "The date cannot be in the future.";
    public const string ClaimsMustBeMadeWithinYear = "Claims must be made within a year.";
    public const string EnterAmount = "Enter the amount.";
    public const string SingleClaimCanBeAtMostFormat = "A single claim can be at most {0}.";
    public const string SayWhatItWasFor = "Say what it was for.";
    public const string ReceiptFileIsEmpty = "The receipt file is empty.";
    public const string ReceiptCanBeAtMost5 = "The receipt can be at most 5 MB.";
    public const string AttachPDFJPGPNGOrWEBP = "Attach a PDF, JPG, PNG or WEBP file.";
    public const string ExpenseAmountMustBeGreaterThan = "Expense amount must be greater than zero.";
    public const string ExpenseDescriptionIsRequired = "Expense description is required.";
    public const string CannotApproveExpenseInStatusFormat = "Cannot approve an expense in {0} status.";
    public const string CannotRejectExpenseInStatusFormat = "Cannot reject an expense in {0} status.";
}
