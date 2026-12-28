using System.Text;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Overtime.Common;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Application.Features.Overtime.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Handlers;

/// <summary>Handler for <see cref="GetOvertimeRegisterQuery"/> and <see cref="ExportOvertimeRegisterQuery"/>.</summary>
public class OvertimeRegisterQueryHandlers :
    IRequestHandler<GetOvertimeRegisterQuery, ApiResponse<OvertimeRegisterDto>>,
    IRequestHandler<ExportOvertimeRegisterQuery, ApiResponse<OvertimeRegisterFileDto>>
{
    private readonly IOvertimeRequestRepository _requests;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OvertimeRegisterQueryHandlers(IOvertimeRequestRepository requests, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _requests = requests;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRegisterDto>> Handle(GetOvertimeRegisterQuery request, CancellationToken cancellationToken)
    {
        var register = await BuildAsync(request.Year, request.Month, cancellationToken);
        return register == null
            ? ApiResponse<OvertimeRegisterDto>.Fail(OvertimeMessages.NoCompanySelected)
            : ApiResponse<OvertimeRegisterDto>.Success(register);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimeRegisterFileDto>> Handle(ExportOvertimeRegisterQuery request, CancellationToken cancellationToken)
    {
        var register = await BuildAsync(request.Year, request.Month, cancellationToken);
        if (register == null)
        {
            return ApiResponse<OvertimeRegisterFileDto>.Fail(OvertimeMessages.NoCompanySelected);
        }

        var csv = OvertimeRegister.ToCsv(register);
        return ApiResponse<OvertimeRegisterFileDto>.Success(
            new OvertimeRegisterFileDto(OvertimeRegister.FileName(request.Year, request.Month), ContentTypes.Csv,
                Convert.ToBase64String(Encoding.UTF8.GetBytes(csv))),
            OvertimeMessages.RegisterGenerated);
    }

    private async Task<OvertimeRegisterDto?> BuildAsync(int year, int month, CancellationToken cancellationToken)
    {
        if (_tenant.ResolveCompanyId() is not int companyId || companyId <= 0)
        {
            return null;
        }

        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);
        var approved = await _requests.GetApprovedBetweenAsync(companyId, from, to, cancellationToken);
        var runs = await _requests.GetRunPeriodsAsync(
            approved.Where(o => o.PayrollRunId.HasValue).Select(o => o.PayrollRunId!.Value).Distinct().ToList(), cancellationToken);
        var pending = await _requests.CountPendingBetweenAsync(companyId, from, to, cancellationToken);
        var runUuids = await _ids.FindRunUuidsAsync(approved.Select(o => o.PayrollRunId), cancellationToken);
        return OvertimeRegister.Build(year, month, approved, runs, runUuids, pending);
    }
}
