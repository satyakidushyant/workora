using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>A page of the company's job postings with the headline numbers.</summary>
public record GetJobPostingsQuery : PagedQueryBase, IRequest<ApiResponse<JobPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public Guid? CompanyId { get; init; }

    /// <summary>One status.</summary>
    public JobStatus? Status { get; init; }

    /// <summary>One department.</summary>
    public Guid? DepartmentId { get; init; }
}
