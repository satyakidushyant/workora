using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.AttendanceDevices.Common;
using Workora.Application.Features.AttendanceDevices.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Takes punches HR sends for the active company. They go through the same steps as a registered device's punches: matched to
/// employees of this company only, kept as received, and turned into check-in and check-out (FR-17.2).
/// </summary>
public class PushBiometricDevicePunchesCommandHandler : IRequestHandler<PushBiometricDevicePunchesCommand, ApiResponse<int>>
{
    private readonly IPunchProcessor _punches;
    private readonly ITenantContext _tenant;

    public PushBiometricDevicePunchesCommandHandler(IPunchProcessor punches, ITenantContext tenant)
    {
        _punches = punches;
        _tenant = tenant;
    }

    public async Task<ApiResponse<int>> Handle(PushBiometricDevicePunchesCommand request, CancellationToken cancellationToken)
    {
        if (_tenant.ResolveCompanyId() is not int companyId || companyId <= 0)
        {
            return ApiResponse<int>.Fail(AttendanceDeviceMessages.NoCompany);
        }

        var punches = request.Punches.Select(p => new DevicePunchDto(p.EmployeeCode ?? string.Empty, p.PunchTimestamp)).ToList();
        var result = await _punches.ProcessAsync(companyId, null, PunchSource.Upload, punches, cancellationToken);
        return ApiResponse<int>.Success(result.Applied, AttendanceMessages.BiometricPunchesIngested);
    }
}
