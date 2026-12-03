using FluentValidation;
using MediatR;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries;

/// <summary>
/// Builds a monthly statutory return file from the company's approved payroll.
/// </summary>
public record ExportStatutoryReturnQuery(StatutoryReturnKind Kind, int Month, int Year, int? CompanyId) : IRequest<ApiResponse<StatutoryExportFileDto>>;
