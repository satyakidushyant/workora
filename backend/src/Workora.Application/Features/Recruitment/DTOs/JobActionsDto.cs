namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>What the caller may do with a job posting.</summary>
public record JobActionsDto(bool Edit, bool Publish, bool Hold, bool Close, bool Reopen, bool AddCandidate);
