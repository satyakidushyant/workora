using MediatR;
using Workora.Application.Features.FinancialYears.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FinancialYears.Queries;

/// <summary>The active company's financial years.</summary>
public sealed record GetFinancialYearsQuery : IRequest<ApiResponse<FinancialYearListDto>>;

/// <summary>The active company's current year and the year containing today.</summary>
public sealed record GetCurrentFinancialYearQuery : IRequest<ApiResponse<CurrentFinancialYearDto>>;
