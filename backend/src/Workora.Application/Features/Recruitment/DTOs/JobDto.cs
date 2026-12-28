using Workora.Application.Features.Recruitment.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>A job posting with its candidate counts.</summary>
public record JobDto(
    Guid Id,
    string Title,
    Guid DepartmentId,
    string DepartmentName,
    EmploymentType EmploymentType,
    string Location,
    int ExperienceYearsMin,
    int ExperienceYearsMax,
    decimal? SalaryMin,
    decimal? SalaryMax,
    int Openings,
    JobStatus Status,
    DateOnly? ClosingDate,
    string Description,
    string Requirements,
    DateTimeOffset CreatedAt,
    StageCountsDto Counts,
    JobActionsDto Actions)
{
    /// <summary>Maps a posting loaded with its department.</summary>
    public static JobDto From(JobPosting j, StageCountsDto counts, RecruitmentActor actor) => new(
        j.Uuid, j.Title, j.Department?.Uuid ?? Guid.Empty, j.Department?.Name ?? string.Empty, j.EmploymentType, j.Location,
        j.ExperienceYearsMin, j.ExperienceYearsMax, j.SalaryMin, j.SalaryMax, j.Openings, j.Status, j.ClosingDate,
        j.Description, j.Requirements, j.CreatedAt, counts, actor.Actions(j));
}
