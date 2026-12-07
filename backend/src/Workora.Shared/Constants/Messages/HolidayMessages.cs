namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for holidays and weekly days off.</summary>
public static class HolidayMessages
{
    public const string Created = "Holiday added.";
    public const string Updated = "Holiday saved.";
    public const string Deleted = "Holiday removed.";
    public const string NotFound = "Holiday not found.";
    public const string ActionNotAllowed = "You cannot change the holiday calendar.";
    public const string NoCompany = "Choose a company first.";
    public const string ClashFormat = "{0} is already a holiday on that date for these people.";
    public const string ClashInImport = "Listed twice for the same people.";
    public const string BranchNotFound = "Choose a branch of this company.";
    public const string ImportedFormat = "{0} holidays added, {1} skipped.";
    public const string ImportEmpty = "Add at least one holiday to import.";
    public const string ImportTooLong = "Import at most 100 holidays at a time.";
    public const string WeeklyOffUpdated = "Weekly days off saved.";
    public const string NameRequired = "Enter the holiday name.";
    public const string NameTooLong = "Use at most 150 characters for the name.";
    public const string DescriptionTooLong = "Use at most 500 characters for the note.";
    public const string DateOutOfRange = "Choose a date between the years 2000 and 2100.";
    public const string TypeInvalid = "Choose the kind of holiday.";
    public const string ValidIdIsRequired = "Valid Id is required.";
    public const string YearOutOfRange = "Choose a year between 2000 and 2100.";
    public const string WeeklyOffDaysRequired = "Choose at least one weekly day off.";
    public const string WeeklyOffDaysTooMany = "At least one day a week must be a working day.";
    public const string WeeklyOffDaysRepeated = "Choose each day once.";
    public const string WeeklyOffDayInvalid = "Choose days from Sunday to Saturday.";
    public const string AlternateSaturdayWithSaturday = "Saturday is already off every week.";
    public const string PolicyNameRequired = "Give the policy a name of up to 100 characters.";
    public const string PolicyNameTaken = "Another weekly-off policy already has this name.";
    public const string PolicyNotFound = "Weekly-off policy not found.";
    public const string PolicyBranchesInvalid = "Choose branches of this company, each once.";
    public const string PolicyCreated = "Weekly-off policy added.";
    public const string PolicyUpdated = "Weekly-off policy saved.";
    public const string PolicyDeleted = "Weekly-off policy removed; its branches follow the company's weekly days off.";
}
