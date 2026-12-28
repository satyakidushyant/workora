using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>Gets every payslip of an approved or paid run as print-ready pages in a ZIP (FR-28.4).</summary>
/// <param name="Id">The run.</param>
public sealed record DownloadRunPayslipsQuery(Guid Id) : IRequest<ApiResponse<PayslipArchiveFile>>;
