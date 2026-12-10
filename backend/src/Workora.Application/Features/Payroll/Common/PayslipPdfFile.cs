using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>A payslip's PDF as a download.</summary>
public static class PayslipPdfFile
{
    /// <summary>The PDF of <paramref name="slip"/> under its file name.</summary>
    public static PayslipArchiveFile Of(PayslipArchiveRun run, PayslipArchiveSlip slip, CompanyLogo? logo = null) =>
        new(new MemoryStream(PayslipPdf.Build(run, slip, logo)), PayslipPdf.FileName(run, slip), "application/pdf");
}
