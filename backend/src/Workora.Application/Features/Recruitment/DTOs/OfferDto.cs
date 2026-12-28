using Workora.Application.Features.Recruitment.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>An offer (status <c>Expired</c> when a sent offer's link has lapsed).</summary>
public record OfferDto(
    Guid Id,
    Guid CandidateId,
    string CandidateName,
    string JobTitle,
    Guid? DesignationId,
    string? DesignationTitle,
    decimal OfferedSalary,
    DateOnly JoiningDate,
    string? Notes,
    OfferStatus Status,
    DateTimeOffset? SentAt,
    DateTimeOffset? LinkExpiresAt,
    DateTimeOffset? RespondedAt,
    string? DeclineReason,
    DateTimeOffset CreatedAt,
    OfferActionsDto Actions)
{
    /// <summary>Maps an offer of a candidate loaded with the posting; the designation must be loaded.</summary>
    public static OfferDto From(JobOffer o, Candidate c, RecruitmentActor actor, DateTimeOffset now) => new(
        o.Uuid, c.Uuid, c.FullName, c.JobPosting?.Title ?? string.Empty, o.Designation?.Uuid, o.Designation?.Title, o.OfferedSalary, o.JoiningDate,
        o.Notes, o.StatusAt(now), o.SentAt, o.LinkExpiresAt, o.RespondedAt, o.DeclineReason, o.CreatedAt, actor.Actions(o));
}
