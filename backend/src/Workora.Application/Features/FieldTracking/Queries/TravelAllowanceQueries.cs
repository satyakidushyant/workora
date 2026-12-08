using MediatR;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Queries;

/// <summary>A month's travel allowance for everyone the reader may see: the company with field.manage, direct reports with field.view.</summary>
public sealed record GetTravelAllowanceReportQuery(int Year, int Month) : IRequest<ApiResponse<TravelAllowanceReportDto>>;

/// <summary>The same report as an Excel file.</summary>
public sealed record ExportTravelAllowanceQuery(int Year, int Month) : IRequest<ApiResponse<TravelAllowanceFile>>;

/// <summary>The signed-in employee's travel allowance for a month.</summary>
public sealed record GetMyTravelAllowanceQuery(int Year, int Month) : IRequest<ApiResponse<MyTravelAllowanceDto>>;
