using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Payroll.Common;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Domain.Entities;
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
    private readonly IEntityIdResolver _ids;
    private readonly ITenantContext _tenant;

    public DownloadRunPayslipsQueryHandler(IPayslipArchiveReader reader, ICompanyLogoStore logos, IEntityIdResolver ids, ITenantContext tenant)
    {
        _tenant = tenant;
        _ids = ids;
        _reader = reader;
        _logos = logos;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayslipArchiveFile>> Handle(DownloadRunPayslipsQuery request, CancellationToken cancellationToken)
    {
        _tenant.RequireSensitiveData(PayrollMessages.PayslipFilesNotAvailableInSupport);
        var run = await _reader.RunAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.Id, cancellationToken), cancellationToken);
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
