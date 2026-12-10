namespace Workora.Shared.Constants.Messages;

/// <summary>
/// User-facing messages of the onboarding module.
/// </summary>
public static class OnboardingMessages
{
    // Checklist (the company's template)
    public const string ChecklistItemNotFound = "Checklist item not found.";
    public const string ChecklistItemAdded = "Checklist item added.";
    public const string ChecklistItemUpdated = "Checklist item updated.";
    public const string ChecklistItemRemoved = "Checklist item removed.";
    public const string SuggestedItemsAdded = "Suggested items added to the checklist.";
    public const string NothingToAdd = "The checklist already has every suggested item.";
    public const string TitleIsRequired = "Enter what needs doing.";
    public const string TextTooLong = "This is too long.";
    public const string ChooseOwner = "Choose who does it.";
    public const string ChooseDocument = "Choose a document type.";
    public const string DueDaysOutOfRangeFormat = "Due day must be between {0} and {1} days from joining.";

    // Onboarding of one employee
    public const string OnboardingNotFound = "Onboarding not found.";
    public const string OnboardingStarted = "Onboarding started.";
    public const string OnboardingCancelled = "Onboarding cancelled.";
    public const string ItemAdded = "Item added.";
    public const string ItemNotFound = "Onboarding item not found.";
    public const string ItemUpdated = "Item updated.";
    public const string DocumentUploaded = "Document handed in.";
    public const string ChecklistIsEmpty = "This company's onboarding checklist is empty. Add items under Onboarding → Checklist first.";
    public const string ChooseEmployeeOfThisCompany = "Choose an employee of this company.";
    public const string EmployeeHasLeft = "This employee has left.";
    public const string AlreadyOnboarding = "This employee already has an onboarding.";
    public const string StartDateIsRequired = "Choose the joining date.";
    public const string DueDateIsRequired = "Choose a due date.";
    public const string ReasonIsRequired = "Give a reason.";
    public const string ActionNotAllowed = "You cannot do this.";
    public const string OnboardingIsCancelled = "This onboarding was cancelled.";
    public const string OnboardingIsNotInProgress = "This onboarding is not in progress.";
    public const string ItemIsNotOpen = "This item is already done or waived.";
    public const string ItemIsNotSubmitted = "No document is waiting to be checked.";
    public const string ItemIsNotClosed = "This item is still open.";
    public const string ItemIsNotDocument = "This item does not take a document.";
    public const string MandatoryCannotBeWaived = "A required item cannot be waived.";
    public const string DocumentNotFound = "Document not found.";
    public const string FileIsRequired = "Choose a file.";
    public const string FileIsEmpty = "The file is empty.";
    public const string FileTooLarge = "A document can be at most 5 MB.";
    public const string FileTypeNotAllowed = "Use a PDF, JPG, PNG or WEBP file.";
    public const string NotAnEmployee = "Your account is not linked to an employee record.";

    // Suggested checklist (FR-15.1 examples and the FR-14.4 documents)
    public const string SuggestAadhaar = "Hand in your Aadhaar card";
    public const string SuggestPan = "Hand in your PAN card";
    public const string SuggestPhoto = "Hand in a passport-size photo";
    public const string SuggestEducation = "Hand in your education certificates";
    public const string SuggestBank = "Hand in a cancelled cheque or bank statement";
    public const string SuggestPolicies = "Read and accept the company policies";
    public const string SuggestEmail = "Create the work email account";
    public const string SuggestLaptop = "Hand over the laptop";
    public const string SuggestIdCard = "Issue the ID card";
    public const string SuggestAttendance = "Set up attendance and shift";
    public const string SuggestIntro = "Introduce the team and plan the first week";
    public const string SuggestBankDetails = "Enter bank details for payroll";
}
