using Workora.Application.Features.Recruitment.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>An interview round.</summary>
public record InterviewDto(
    Guid Id,
    int Round,
    Guid InterviewerId,
    string InterviewerName,
    DateTimeOffset ScheduledAt,
    string LocationOrLink,
    InterviewStatus Status,
    InterviewResult? Result,
    int? Rating,
    string? Feedback,
    DateTimeOffset? ConductedAt,
    InterviewActionsDto Actions)
{
    /// <summary>Maps a round loaded with its interviewer.</summary>
    public static InterviewDto From(Interview i, RecruitmentActor actor) => new(
        i.Uuid, i.Round, i.Interviewer?.Uuid ?? Guid.Empty, i.Interviewer != null ? $"{i.Interviewer.FirstName} {i.Interviewer.LastName}".Trim() : string.Empty,
        i.ScheduledAt, i.LocationOrLink, i.Status, i.Result, i.Rating, i.Feedback, i.ConductedAt, actor.Actions(i));
}
