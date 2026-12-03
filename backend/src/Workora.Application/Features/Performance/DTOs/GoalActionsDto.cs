namespace Workora.Application.Features.Performance.DTOs;

/// <summary>What the signed-in user can do with a goal.</summary>
public record GoalActionsDto(bool Edit, bool Progress, bool Cancel);
