using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>An employee's payslip of an approved or paid run as a PDF (FR-28.4).</summary>
/// <param name="RunId">The run.</param>
/// <param name="EmployeeId">The employee.</param>
public sealed record DownloadPayslipPdfQuery(Guid RunId, Guid EmployeeId) : IRequest<ApiResponse<PayslipArchiveFile>>;
