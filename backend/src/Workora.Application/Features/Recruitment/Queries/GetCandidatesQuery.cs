using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Queries;

/// <summary>A page of the company's candidates.</summary>
public record GetCandidatesQuery : PagedQueryBase, IRequest<ApiResponse<CandidatePageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public Guid? CompanyId { get; init; }

    /// <summary>One job posting.</summary>
    public Guid? JobPostingId { get; init; }

    /// <summary>One stage.</summary>
    public CandidateStage? Stage { get; init; }

    /// <summary>Only candidates still in the running (ignored when Stage is set).</summary>
    public bool ActiveOnly { get; init; }
}
