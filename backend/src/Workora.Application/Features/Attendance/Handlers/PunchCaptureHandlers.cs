using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Application.Common.Exceptions;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>Check-in options for the employee, and selfies for HR, managers and the employee themself (FR-17.1).</summary>
public class PunchCaptureHandlers :
    IRequestHandler<GetCheckInOptionsQuery, ApiResponse<CheckInOptionsDto>>,
    IRequestHandler<GetAttendanceSelfieQuery, ApiResponse<AttendanceSelfieContent>>
{
    private readonly IPunchCaptureService _capture;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;
    private readonly IEmployeeRepository _employees;
    private readonly IAttendanceRepository _attendance;
    private readonly IFileStorageService _storage;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    public PunchCaptureHandlers(IPunchCaptureService capture, ICurrentUserService currentUser, IUserRepository users, IEmployeeRepository employees,
        IAttendanceRepository attendance, IFileStorageService storage, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _capture = capture;
        _currentUser = currentUser;
        _users = users;
        _employees = employees;
        _attendance = attendance;
        _storage = storage;
        _tenant = tenant;
    }

    public async Task<ApiResponse<CheckInOptionsDto>> Handle(GetCheckInOptionsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } uuid) return ApiResponse<CheckInOptionsDto>.Fail(UserMessages.ContextUnavailable);
        var user = await _users.GetByUuidAsync(uuid, cancellationToken);
        var employee = user == null ? null : await _employees.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null) return ApiResponse<CheckInOptionsDto>.Fail(EmployeeMessages.NotFound);

        var rules = await _capture.RulesAsync(employee.CompanyId, cancellationToken);
        var branch = employee.Branch;
        var hasPlace = branch is { Latitude: not null, Longitude: not null };
        return ApiResponse<CheckInOptionsDto>.Success(new CheckInOptionsDto(rules.Location, rules.Selfie, branch?.Name, hasPlace,
            hasPlace ? branch!.GeofenceRadiusMeters : null, hasPlace ? branch!.Latitude : null, hasPlace ? branch!.Longitude : null));
    }

    public async Task<ApiResponse<AttendanceSelfieContent>> Handle(GetAttendanceSelfieQuery request, CancellationToken cancellationToken)
    {
        // Like visit photos and documents, selfies are not opened in support mode without superadmin.tenant.sensitive.
        if (!_tenant.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted, PunchCaptureMessages.SelfiesNotAvailableInSupport);
        }

        var record = await _attendance.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<AttendanceRecord>(request.RecordId, cancellationToken), cancellationToken);
        if (record?.Employee == null || !_tenant.AllowedCompanyIds.Contains(record.Employee.CompanyId))
        {
            return ApiResponse<AttendanceSelfieContent>.Fail(PunchCaptureMessages.RecordNotFound);
        }

        if (!PunchPrivacy.SeesOthers(_currentUser))
        {
            var user = _currentUser.UserId is { } uuid ? await _users.GetByUuidAsync(uuid, cancellationToken) : null;
            if (user == null || record.Employee.UserId != user.Id)
            {
                return ApiResponse<AttendanceSelfieContent>.Fail(PunchCaptureMessages.RecordNotFound);
            }
        }

        var key = request.CheckOut ? record.CheckOutSelfieKey : record.CheckInSelfieKey;
        var type = request.CheckOut ? record.CheckOutSelfieType : record.CheckInSelfieType;
        var stream = key == null ? null : await _storage.OpenReadAsync(key, cancellationToken);
        if (stream == null || type == null) return ApiResponse<AttendanceSelfieContent>.Fail(PunchCaptureMessages.SelfieNotFound);

        var extension = type switch { ContentTypes.Jpeg => ".jpg", ContentTypes.Webp => ".webp", _ => ".png" };
        var name = $"selfie-{record.Employee.EmployeeCode}-{record.AttendanceDate:yyyy-MM-dd}-{(request.CheckOut ? "out" : "in")}{extension}";
        return ApiResponse<AttendanceSelfieContent>.Success(new AttendanceSelfieContent(stream, name, type));
    }
}
