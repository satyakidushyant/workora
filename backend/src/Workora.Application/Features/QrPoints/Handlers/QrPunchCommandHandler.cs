using System.Globalization;
using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.QrPoints.Commands;
using Workora.Application.Features.QrPoints.Common;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Handlers;

/// <summary>
/// A scan of a gate screen's code (FR-17.6). The code must be genuine and current, from an active point of the employee's company
/// (and branch, when the point has one). Then the web check-in rules apply: the first scan of the day checks in, the next checks
/// out (also of a night shift begun the day before), a scan within <see cref="QrPointLimits.MinPunchGapMinutes"/> of the last punch
/// changes nothing, and after a check-out the day is closed. Location and selfie are taken as for web check-in.
/// </summary>
public class QrPunchCommandHandler : IRequestHandler<QrPunchCommand, ApiResponse<QrPunchResultDto>>
{
    private readonly IQrPointRepository _points;
    private readonly IQrCodeKeys _keys;
    private readonly IAttendanceRepository _attendance;
    private readonly IEmployeeRepository _employees;
    private readonly IUserRepository _users;
    private readonly IShiftRepository _shifts;
    private readonly ICurrentUserService _currentUser;
    private readonly IPunchCaptureService _capture;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="QrPunchCommandHandler"/> class.</summary>
    public QrPunchCommandHandler(IQrPointRepository points, IQrCodeKeys keys, IAttendanceRepository attendance, IEmployeeRepository employees,
        IUserRepository users, IShiftRepository shifts, ICurrentUserService currentUser, IPunchCaptureService capture, IUnitOfWork unitOfWork,
        IMapper mapper, IDateTimeProvider clock)
    {
        _points = points;
        _keys = keys;
        _attendance = attendance;
        _employees = employees;
        _users = users;
        _shifts = shifts;
        _currentUser = currentUser;
        _capture = capture;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _clock = clock;
    }

    private static ApiResponse<QrPunchResultDto> Fail(string message) => ApiResponse<QrPunchResultDto>.Fail(message);

    /// <inheritdoc />
    public async Task<ApiResponse<QrPunchResultDto>> Handle(QrPunchCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userUuid) return Fail(UserMessages.ContextUnavailable);
        var user = await _users.GetByUuidAsync(userUuid, cancellationToken);
        if (user == null) return Fail(UserMessages.NotFound);
        var employee = await _employees.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null) return Fail(EmployeeMessages.NotFound);

        var now = _clock.UtcNow;
        var parts = QrCodes.Read(request.Code);
        if (parts == null) return Fail(QrPointMessages.CodeExpired);

        // The organization's filters hide another organization's points, so "not found" reads as another company too.
        var point = await _points.GetWithBranchAsync(parts.Uuid, cancellationToken);
        if (point == null) return Fail(QrPointMessages.OtherCompany);
        if (!QrCodes.IsGenuine(parts, _keys.KeyFor(point.Uuid, point.KeyVersion)) || !QrCodes.IsCurrent(parts.Window, now))
        {
            return Fail(QrPointMessages.CodeExpired);
        }

        if (point.CompanyId != employee.CompanyId) return Fail(QrPointMessages.OtherCompany);
        if (!point.IsActive) return Fail(QrPointMessages.ScanPointOff);
        if (point.BranchId is int branchId && employee.BranchId != branchId)
        {
            return Fail(string.Format(QrPointMessages.OtherBranchFormat, point.Branch?.Name));
        }

        var timeZone = employee.Branch?.Timezone;
        var (today, localTime) = AttendanceClock.Local(now, timeZone);
        var existing = await _attendance.GetByDateAsync(employee.Id, today, cancellationToken);

        AttendanceRecord? toCheckOut = null;
        if (existing?.CheckInTime != null)
        {
            if (TooSoon(existing, now)) return Unchanged(existing, point, timeZone);
            if (existing.CheckOutTime != null) return Fail(QrPointMessages.AlreadyCheckedInAndOut);
            toCheckOut = existing;
        }
        else
        {
            // A night shift that started yesterday is checked out the next morning.
            var yesterday = await _attendance.GetByDateAsync(employee.Id, today.AddDays(-1), cancellationToken);
            if (PunchRecorder.IsOpenNightShift(yesterday))
            {
                if (TooSoon(yesterday, now)) return Unchanged(yesterday, point, timeZone);
                toCheckOut = yesterday;
            }
        }

        return toCheckOut != null
            ? await CheckOutAsync(employee, toCheckOut, point, request, now, cancellationToken)
            : await CheckInAsync(employee, existing, point, request, now, today, localTime, cancellationToken);
    }

    private async Task<ApiResponse<QrPunchResultDto>> CheckInAsync(Employee employee, AttendanceRecord? existing, QrPoint point, QrPunchCommand request,
        DateTimeOffset now, DateOnly today, TimeOnly localTime, CancellationToken cancellationToken)
    {
        if (today < employee.HireDate) return Fail(string.Format(AttendanceMessages.YouCanCheckInFromYourFormat, employee.HireDate));
        if (employee.TerminationDate.HasValue && today > employee.TerminationDate.Value) return Fail(AttendanceMessages.YourEmploymentHasEnded);

        var assignment = await _shifts.GetActiveAssignmentAsync(employee.Id, today, cancellationToken);
        var status = PunchRecorder.CheckInStatus(localTime, assignment?.Shift);

        // Last, as it stores the selfie.
        var (capture, refused) = await _capture.CaptureAsync(employee, request.Location, request.Selfie, cancellationToken);
        if (capture == null) return Fail(refused!);

        var record = PunchRecorder.CheckIn(employee.Id, existing, today, now, status, assignment,
            capture with { Method = PunchMethod.Qr, QrPointId = point.Id }, null, employee.Branch?.Timezone);
        if (existing != null)
        {
            _attendance.Update(existing);
        }
        else
        {
            await _attendance.AddAsync(record, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<QrPunchResultDto>.Success(Result(QrPunchAction.CheckIn, record, point), AttendanceMessages.CheckedIn);
    }

    private async Task<ApiResponse<QrPunchResultDto>> CheckOutAsync(Employee employee, AttendanceRecord record, QrPoint point, QrPunchCommand request,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Last, as it stores the selfie.
        var (capture, refused) = await _capture.CaptureAsync(employee, request.Location, request.Selfie, cancellationToken);
        if (capture == null) return Fail(refused!);

        var shortDay = PunchRecorder.CheckOut(record, now, capture with { Method = PunchMethod.Qr, QrPointId = point.Id }, employee.Branch?.Timezone);
        _attendance.Update(record);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<QrPunchResultDto>.Success(Result(QrPunchAction.CheckOut, record, point), PunchRecorder.CheckOutMessage(record, shortDay));
    }

    // A second scan straight after the first (the phone read the code twice, or the employee scanned again) must not check them out.
    private static bool TooSoon(AttendanceRecord record, DateTimeOffset now) =>
        (record.CheckOutTime ?? record.CheckInTime) is { } last && now - last < TimeSpan.FromMinutes(QrPointLimits.MinPunchGapMinutes);

    private ApiResponse<QrPunchResultDto> Unchanged(AttendanceRecord record, QrPoint point, string? timeZone)
    {
        var (format, at) = record.CheckOutTime is { } outAt
            ? (QrPointMessages.AlreadyCheckedOutAtFormat, outAt)
            : (QrPointMessages.AlreadyCheckedInAtFormat, record.CheckInTime!.Value);
        var local = AttendanceClock.Local(at, timeZone).Time.ToString(QrPointLimits.PunchTimeFormat, CultureInfo.InvariantCulture);
        return ApiResponse<QrPunchResultDto>.Success(Result(QrPunchAction.None, record, point), string.Format(format, local));
    }

    private QrPunchResultDto Result(QrPunchAction action, AttendanceRecord record, QrPoint point) =>
        QrPunchResultDto.From(action, _mapper.Map<AttendanceRecordDto>(record), point.Name);
}
