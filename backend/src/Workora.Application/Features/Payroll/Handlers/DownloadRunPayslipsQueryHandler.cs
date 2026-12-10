using MediatR;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Handlers;

/// <summary>Handler for <see cref="DownloadRunPayslipsQuery"/>.</summary>
public sealed class DownloadRunPayslipsQueryHandler : IRequestHandler<DownloadRunPayslipsQuery, ApiResponse<PayslipArchiveFile>>
{
    private readonly IPayslipArchiveReader _reader;

    /// <summary>Initializes a new instance of the <see cref="DownloadRunPayslipsQueryHandler"/> class.</summary>
    private readonly ICompanyLogoStore _logos;

    public DownloadRunPayslipsQueryHandler(IPayslipArchiveReader reader, ICompanyLogoStore logos)
    {
        _reader = reader;
        _logos = logos;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayslipArchiveFile>> Handle(DownloadRunPayslipsQuery request, CancellationToken cancellationToken)
    {
        var run = await _reader.RunAsync(request.Id, cancellationToken);
        if (run == null) return ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.RunNotFound);
        if (run.Status is not (PayrollStatus.Approved or PayrollStatus.Disbursed))
        {
            return ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.PayslipsOnlyWhenApproved);
        }

        var slips = await _reader.PayslipsAsync(run.Id, cancellationToken: cancellationToken);
        if (slips.Count == 0) return ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.ThisPayrollHasNoPayslipsAssign);

        var bytes = PayslipArchive.Build(run, slips, await _logos.LoadAsync(run.Issuer.LogoFileKey, cancellationToken));
        return ApiResponse<PayslipArchiveFile>.Success(new PayslipArchiveFile(new MemoryStream(bytes), PayslipArchive.ZipName(run), "application/zip"));
    }
}
