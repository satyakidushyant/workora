using Workora.Domain.Enums;

namespace Workora.Application.Features.WorkoraAI.DTOs;

/// <summary>An earlier message of the conversation, sent with a new question.</summary>
/// <param name="FromUser">True for the person's message, false for the assistant's reply.</param>
/// <param name="Text">The message text.</param>
public record AssistantTurnDto(bool FromUser, string Text);

/// <summary>One figure of an answer, such as a leave type and its days left.</summary>
public record AssistantFactDto(string Label, string Value);

/// <summary>The assistant's answer.</summary>
/// <param name="Reply">The answer text.</param>
/// <param name="Topic">What the answer is about; null for help or an unmatched question.</param>
/// <param name="Source">Who wrote it: built-in matching or Claude.</param>
/// <param name="Facts">The figures behind the answer.</param>
public record AssistantAnswerDto(string Reply, AssistantTopic? Topic, AssistantSource Source, IReadOnlyList<AssistantFactDto> Facts);

/// <summary>What the caller may ask about, and whether Claude answers.</summary>
/// <param name="Topics">Topics the caller's plan and access allow.</param>
/// <param name="ClaudeEnabled">True when questions are answered by Claude.</param>
public record AssistantOptionsDto(IReadOnlyList<AssistantTopic> Topics, bool ClaudeEnabled);
