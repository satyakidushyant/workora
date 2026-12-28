using MediatR;
using Workora.Application.Features.Reports.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Queries;

/// <summary>The data sets, columns and saved reports the caller may use in the report builder.</summary>
public sealed record GetReportBuilderOptionsQuery : IRequest<ApiResponse<ReportBuilderOptionsDto>>;

/// <summary>Runs a builder report; <paramref name="AllCompanies"/> combines every company of the caller.</summary>
public sealed record RunReportQuery(ReportDefinitionDto Definition, bool AllCompanies = false) : IRequest<ApiResponse<ReportBuilderResultDto>>;

/// <summary>A builder report as an Excel file with every row; <paramref name="Name"/> names the file.</summary>
public sealed record ExportBuiltReportQuery(ReportDefinitionDto Definition, bool AllCompanies = false, string? Name = null) : IRequest<ApiResponse<ReportFile>>;

/// <summary>Saves a builder report under a name (a new one when <paramref name="Id"/> is null).</summary>
public sealed record SaveReportCommand(Guid? Id, string Name, bool IsShared, ReportDefinitionDto Definition) : IRequest<ApiResponse<SavedReportDto>>;

/// <summary>Deletes one of the caller's saved reports.</summary>
public sealed record DeleteSavedReportCommand(Guid Id) : IRequest<ApiResponse<bool>>;
