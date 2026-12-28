using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>One of the signed-in employee's own released payslips as a PDF (FR-28.4).</summary>
/// <param name="PayslipId">The payslip.</param>
public sealed record DownloadMyPayslipPdfQuery(Guid PayslipId) : IRequest<ApiResponse<PayslipArchiveFile>>;
