using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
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

/// <summary>Handler for <see cref="DownloadMyPayslipPdfQuery"/>: only the person's own payslips, once their run is approved.</summary>
public sealed class DownloadMyPayslipPdfQueryHandler : IRequestHandler<DownloadMyPayslipPdfQuery, ApiResponse<PayslipArchiveFile>>
{
    private readonly IPayslipArchiveReader _reader;
    private readonly IPayrollRepository _payroll;
    private readonly IEmployeeRepository _employees;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly ICompanyLogoStore _logos;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the <see cref="DownloadMyPayslipPdfQueryHandler"/> class.</summary>
    public DownloadMyPayslipPdfQueryHandler(IPayslipArchiveReader reader, IPayrollRepository payroll, IEmployeeRepository employees,
        IUserRepository users, ICurrentUserService currentUser, ICompanyLogoStore logos, IEntityIdResolver ids)
    {
        _ids = ids;
        _logos = logos;
        _reader = reader;
        _payroll = payroll;
        _employees = employees;
        _users = users;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PayslipArchiveFile>> Handle(DownloadMyPayslipPdfQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid uuid) return ApiResponse<PayslipArchiveFile>.Fail(UserMessages.ContextUnavailable);
        var user = await _users.GetByUuidAsync(uuid, cancellationToken);
        if (user == null) return ApiResponse<PayslipArchiveFile>.Fail(UserMessages.NotFound);
        var employee = await _employees.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null) return ApiResponse<PayslipArchiveFile>.Fail(EmployeeMessages.NoEmployeeLinkedToUser);

        // Someone else's payslip, or one not released yet, reads as not found.
        var payslip = await _payroll.GetPayslipByIdAsync(await _ids.IdOrNoMatchAsync<Payslip>(request.PayslipId, cancellationToken), cancellationToken);
        if (payslip == null || payslip.EmployeeId != employee.Id) return ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.PayslipNotFound);
        var run = await _reader.RunAsync(payslip.PayrollRunId, cancellationToken);
        if (run == null || run.Status is not (PayrollStatus.Approved or PayrollStatus.Disbursed))
        {
            return ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.PayslipNotFound);
        }

        var slip = (await _reader.PayslipsAsync(run.Id, employee.Id, cancellationToken)).FirstOrDefault();
        return slip == null
            ? ApiResponse<PayslipArchiveFile>.Fail(PayrollMessages.PayslipNotFound)
            : ApiResponse<PayslipArchiveFile>.Success(PayslipPdfFile.Of(run, slip, await _logos.LoadAsync(run.Issuer.LogoFileKey, cancellationToken)));
    }
}
