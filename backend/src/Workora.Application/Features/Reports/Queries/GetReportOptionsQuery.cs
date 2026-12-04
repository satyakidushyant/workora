using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>What the caller may see in Reports.</summary>
public sealed record GetReportOptionsQuery : IRequest<ApiResponse<ReportOptionsDto>>;
