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

/// <summary>Handler for <see cref="DownloadPayslipPdfQuery"/>.</summary>
public sealed class DownloadPayslipPdfQueryHandler : IRequestHandler<DownloadPayslipPdfQuery, ApiResponse<PayslipArchiveFile>>
{
    private readonly IPayslipArchiveReader _reader;

    /// <summary>Initializes a new instance of the <see cref="DownloadPayslipPdfQueryHandler"/> class.</summary>
    private readonly ICompanyLogoStore _logos;
    private readonly IEntityIdResolver _ids;
    private readonly ITenantContext _tenant;

    public DownloadPayslipPdfQueryHandler(IPayslipArchiveReader reader, ICompanyLogoStore logos, IEntityIdResolver ids, ITenantContext tenant)
    {
        _tenant = tenant;
        _ids = ids;
        _reader = reader;
        _logos = logos;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayslipArchiveFile>> Handle(DownloadPayslipPdfQuery request, CancellationToken cancellationToken)
    {
        _tenant.RequireSensitiveData(PayrollMessages.PayslipFilesNotAvailableInSupport);
        var run = await _reader.RunAsync(await _ids.IdOrNoMatchAsync<PayrollRun>(request.RunId, cancellationToken), cancellationToken);
        if (run == null) return ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.RunNotFound);
        if (run.Status is not (PayrollStatus.Approved or PayrollStatus.Disbursed))
        {
            return ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.PayslipsOnlyWhenApproved);
        }

        var slip = (await _reader.PayslipsAsync(run.Id, await _ids.IdOrNoMatchAsync<Employee>(request.EmployeeId, cancellationToken), cancellationToken)).FirstOrDefault();
        return slip == null
            ? ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.PayslipNotFound)
            : ApiResponse<PayslipArchiveFile>.Success(PayslipPdfFile.Of(run, slip, await _logos.LoadAsync(run.Issuer.LogoFileKey, cancellationToken)));
    }
}
