namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages of company settings.</summary>
public static class SystemSettingMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string Listed = "Settings loaded.";
    public const string Updated = "Settings saved.";
    public const string NothingToSave = "Change at least one setting.";
    public const string UnknownFormat = "{0} is not a setting.";
    public const string ListedTwiceFormat = "{0} is listed twice.";
    public const string RangeFormat = "Enter a value from {0} to {1}.";
    public const string RangeOrZeroFormat = "Enter 0 ({0}) or a value from {1} to {2}.";
    public const string WholeNumber = "Enter a whole number.";
    public const string CheckValues = "Check the values.";
    public const string PlatformListed = "Platform defaults loaded.";
    public const string PlatformUpdated = "Platform defaults saved. Companies that have not chosen their own value use them now.";

    /// <summary>A setting each company chooses for itself, e.g. the leave year.</summary>
    public const string NoPlatformDefaultFormat = "{0} is chosen by each company and has no platform default.";

    /// <summary>The leave year cannot change once leave has been applied for.</summary>
    public const string LeaveYearFixed = "Leave has already been applied for in this company, so the leave year can no longer change.";
}
