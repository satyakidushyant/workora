using Workora.Shared.Constants.Domain;

namespace Workora.Infrastructure.Ai;

/// <summary>The optional Claude connection of the AI assistant (section <c>Ai:Anthropic</c>). Off while <see cref="ApiKey"/> is empty.</summary>
public class ClaudeSettings
{
    /// <summary>The Anthropic API key; empty keeps Claude off.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The model.</summary>
    public string Model { get; set; } = AssistantLimits.DefaultClaudeModel;

    /// <summary>Most tokens for one reply.</summary>
    public int MaxTokens { get; set; } = AssistantLimits.DefaultClaudeMaxTokens;

    /// <summary>Effort: low, medium or high. Low suits short answers from lookups.</summary>
    public string Effort { get; set; } = "low";

    /// <summary>Another API address, such as a proxy or a test server; empty for Anthropic's.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Seconds to wait for one API call.</summary>
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>True when an API key is set.</summary>
    public bool IsEnabled => !string.IsNullOrWhiteSpace(ApiKey);
}
