namespace Workora.Application.Features.Tasks.DTOs;

/// <summary>What the signed-in user can do with a task.</summary>
public record TaskActionsDto(bool Start, bool Pause, bool Submit, bool Complete, bool SendBack, bool Reopen, bool Cancel, bool Edit, bool Comment);
