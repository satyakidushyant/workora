namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of the AI assistant.
/// </summary>
public static class AssistantLimits
{
    /// <summary>Longest question.</summary>
    public const int MaxQuestionLength = 1000;

    /// <summary>Most earlier turns sent with a question.</summary>
    public const int MaxHistoryTurns = 10;

    /// <summary>Longest earlier turn.</summary>
    public const int MaxHistoryTextLength = 4000;

    /// <summary>Most times Claude may call tools for one question.</summary>
    public const int MaxToolRounds = 5;

    /// <summary>Most policies listed in an answer.</summary>
    public const int MaxPolicies = 5;

    /// <summary>Most policies read for one search.</summary>
    public const int PolicyPageSize = 50;

    /// <summary>Most open tasks listed in an answer.</summary>
    public const int MaxTasks = 10;

    /// <summary>Most documents listed in an answer.</summary>
    public const int MaxDocuments = 10;

    /// <summary>Most coming holidays listed in an answer.</summary>
    public const int MaxHolidays = 5;

    /// <summary>Longest policy search text taken from a question.</summary>
    public const int MaxSearchLength = 100;

    /// <summary>Configuration section of the optional Claude connection.</summary>
    public const string ClaudeSection = "Ai:Anthropic";

    /// <summary>Claude model used when none is configured.</summary>
    public const string DefaultClaudeModel = "claude-opus-5-5";

    /// <summary>Most tokens Claude may write for one reply.</summary>
    public const int DefaultClaudeMaxTokens = 8000;
}
