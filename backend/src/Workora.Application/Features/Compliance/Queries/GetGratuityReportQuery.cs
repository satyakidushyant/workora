using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>
/// Gets the active company's gratuity provision on a date (today when not given).
/// </summary>
public record GetGratuityReportQuery(DateOnly? AsOf) : IRequest<ApiResponse<GratuityReportDto>>;
