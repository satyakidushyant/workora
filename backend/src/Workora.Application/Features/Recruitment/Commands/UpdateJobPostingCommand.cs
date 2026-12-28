using MediatR;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Commands;

/// <summary>Changes a job posting that is not closed.</summary>
public record UpdateJobPostingCommand(
    Guid Id,
    Guid DepartmentId,
    string Title,
    string Description,
    string Requirements,
    EmploymentType EmploymentType,
    string Location,
    int ExperienceYearsMin,
    int ExperienceYearsMax,
    decimal? SalaryMin,
    decimal? SalaryMax,
    int Openings,
    DateOnly? ClosingDate) : IRequest<ApiResponse<JobDetailDto>>;
