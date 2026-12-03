using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Assets.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Assets.Queries;

/// <summary>Lists the company's assets.</summary>
public record GetAssetsQuery : PagedQueryBase, IRequest<ApiResponse<AssetPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter.</summary>
    public AssetStatus? Status { get; init; }

    /// <summary>Optional category filter.</summary>
    public string? Category { get; init; }

    /// <summary>Only assets this employee has now.</summary>
    public int? EmployeeId { get; init; }
}
