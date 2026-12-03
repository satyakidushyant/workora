using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>
/// Gets the month's statutory dues from the company's approved payroll.
/// </summary>
public record GetStatutoryReportQuery(int Month, int Year, int? CompanyId) : IRequest<ApiResponse<StatutoryReportDto>>;
