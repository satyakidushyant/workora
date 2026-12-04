namespace Workora.Application.Features.Policies.DTOs;

/// <summary>The draft version's text, what changed and when it takes effect (today when empty).</summary>
public record PolicyDraftRequest(string? Content, string? ChangeNote, DateOnly? EffectiveDate);
