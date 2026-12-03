using MediatR;
using Workora.Application.Features.Reports.Commands;
using Workora.Application.Features.Reports.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Reports.Handlers;

/// <summary>
/// Handler for <see cref="ExportCustomReportCommand"/>.
/// </summary>
public class ExportCustomReportCommandHandler : IRequestHandler<ExportCustomReportCommand, ApiResponse<CustomReportExportDto>>
{
    /// <summary>
    /// Handles custom dynamic report export generation.
    /// </summary>
    public Task<ApiResponse<CustomReportExportDto>> Handle(ExportCustomReportCommand request, CancellationToken cancellationToken)
    {
        var dto = new CustomReportExportDto
        {
            FileName = $"{request.ReportType}_Report_{request.FromDate:yyyyMMdd}_{request.ToDate:yyyyMMdd}.xlsx",
            DownloadUrl = $"/api/v1/reports/download-export?type={request.ReportType}"
        };

        return Task.FromResult(ApiResponse<CustomReportExportDto>.Success(dto, ResponseMessage.CustomReportExportGenerated.GetDescription()));
    }
}
