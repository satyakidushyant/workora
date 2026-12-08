namespace Workora.Shared.Constants.Messages;

/// <summary>Messages of the payroll approval chain (FR-28.3).</summary>
public static class PayrollApprovalMessages
{
    public const string LevelsSaved = "Payroll approval levels saved.";
    public const string LevelsCleared = "Payroll approval levels removed. One approval now approves a run.";
    public const string TooManyLevels = "Add at most 5 approval levels.";
    public const string NameRequired = "Give each level a name.";
    public const string NameTooLong = "A level name can have at most 50 characters.";
    public const string NamesRepeated = "Give each level a different name.";
    public const string RoleNotApprover = "Choose a role that may approve payroll.";
    public const string NoCompany = "Choose a company first.";

    /// <summary>{0}: the level signed; {1}: the level waiting next.</summary>
    public const string SignedFormat = "Signed for {0}. The run now waits for {1}.";

    /// <summary>{0}: the level waiting.</summary>
    public const string NotYourLevelFormat = "This run is waiting for {0}. Only someone with that level's role can sign it.";

    public const string AlreadySigned = "You have already signed this run at another level. Someone else must sign the next level.";
    public const string NoChain = "This company has no approval levels, so there is nothing to send back. Calculate the run again or cancel it instead.";
    public const string NotAnApprover = "Only someone who signs one of the approval levels can send a run back.";
    public const string OnlyCalculated = "Only a calculated run that is not approved yet can be sent back.";
    public const string ReasonRequired = "Say why the run is sent back.";
    public const string ReasonTooLong = "Keep the reason to 500 characters.";
    public const string SentBack = "The run was sent back. Its signatures were cleared.";

    public const string WaitingTitle = "Payroll waiting for your approval";

    /// <summary>{0}: the month; {1}: the level.</summary>
    public const string WaitingFormat = "Payroll for {0} is waiting for {1} to approve it.";

    /// <summary>{0}: the month. Without approval levels.</summary>
    public const string ReadyFormat = "Payroll for {0} is calculated and waiting for approval.";

    public const string SentBackTitle = "Payroll sent back";

    /// <summary>{0}: the month; {1}: who; {2}: the reason.</summary>
    public const string SentBackFormat = "Payroll for {0} was sent back by {1}: {2}";
}
