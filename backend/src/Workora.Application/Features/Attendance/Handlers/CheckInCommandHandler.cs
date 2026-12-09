using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="CheckInCommand"/>.
/// </summary>
public class CheckInCommandHandler : IRequestHandler<CheckInCommand, ApiResponse<AttendanceRecordDto>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IShiftRepository _shiftRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPunchCaptureService _capture;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckInCommandHandler"/> class.
    /// </summary>
    public CheckInCommandHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        IShiftRepository shiftRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPunchCaptureService capture)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _shiftRepository = shiftRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _capture = capture;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AttendanceRecordDto>> Handle(CheckInCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId == null)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(UserMessages.ContextUnavailable);
        }

        var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken);
        if (user == null)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(UserMessages.NotFound);
        }

        var employee = await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(EmployeeMessages.NotFound);
        }

        var now = DateTimeOffset.UtcNow;
        var (today, localTime) = AttendanceClock.Local(now, employee.Branch?.Timezone);
        if (today < employee.HireDate)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(string.Format(AttendanceMessages.YouCanCheckInFromYourFormat, employee.HireDate));
        }

        if (employee.TerminationDate.HasValue && today > employee.TerminationDate.Value)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(AttendanceMessages.YourEmploymentHasEnded);
        }

        var existing = await _attendanceRepository.GetByDateAsync(employee.Id, today, cancellationToken);
        if (existing != null && existing.CheckInTime.HasValue)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(AttendanceMessages.AlreadyCheckedIn);
        }

        var shiftAssignment = await _shiftRepository.GetActiveAssignmentAsync(employee.Id, today, cancellationToken);
        var status = AttendanceStatus.Present;

        if (shiftAssignment?.Shift != null)
        {
            // Lateness is judged on the branch's wall clock, not UTC.
            if (AttendanceClock.IsLate(localTime, shiftAssignment.Shift.StartTime, shiftAssignment.Shift.GracePeriodMinutes))
            {
                status = AttendanceStatus.Late;
            }
        }

        // Last, as it stores the selfie.
        var (capture, refused) = await _capture.CaptureAsync(employee, request.Location, request.Selfie, cancellationToken);
        if (capture == null) return ApiResponse<AttendanceRecordDto>.Fail(refused!);

        AttendanceRecord record;
        if (existing != null)
        {
            existing.CheckIn(now, status);
            _attendanceRepository.Update(existing);
            record = existing;
        }
        else
        {
            record = AttendanceRecord.Create(
                employee.Id,
                today,
                now,
                null,
                status,
                0,
                0,
                shiftAssignment?.ShiftId,
                request.Remarks);

            await _attendanceRepository.AddAsync(record, cancellationToken);
        }

        record.CaptureCheckIn(capture);
        var (lateMinutes, earlyMinutes) = ShiftTiming.For(today, record.CheckInTime, record.CheckOutTime, shiftAssignment?.Shift, employee.Branch?.Timezone);
        record.SetTiming(lateMinutes, earlyMinutes);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<AttendanceRecordDto>(record);
        return ApiResponse<AttendanceRecordDto>.Success(dto, AttendanceMessages.CheckedIn);
    }
}
