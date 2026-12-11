using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="CheckOutCommand"/>.
/// </summary>
public class CheckOutCommandHandler : IRequestHandler<CheckOutCommand, ApiResponse<AttendanceRecordDto>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPunchCaptureService _capture;
    private readonly IFileStorageService _storage;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckOutCommandHandler"/> class.
    /// </summary>
    public CheckOutCommandHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPunchCaptureService capture,
        IFileStorageService storage)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _capture = capture;
        _storage = storage;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AttendanceRecordDto>> Handle(CheckOutCommand request, CancellationToken cancellationToken)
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
        var (today, _) = AttendanceClock.Local(now, employee.Branch?.Timezone);
        var existing = await _attendanceRepository.GetByDateAsync(employee.Id, today, cancellationToken);
        if (existing == null || !existing.CheckInTime.HasValue)
        {
            // A night shift that started yesterday is checked out the next morning.
            var yesterday = await _attendanceRepository.GetByDateAsync(employee.Id, today.AddDays(-1), cancellationToken);
            if (PunchRecorder.IsOpenNightShift(yesterday))
            {
                existing = yesterday;
            }
            else
            {
                return ApiResponse<AttendanceRecordDto>.Fail(AttendanceMessages.MustCheckInFirst);
            }
        }

        // Last, as it stores the selfie.
        var (capture, refused) = await _capture.CaptureAsync(employee, request.Location, request.Selfie, cancellationToken);
        if (capture == null) return ApiResponse<AttendanceRecordDto>.Fail(refused!);

        // Checking out again replaces the earlier check-out and its selfie.
        var replacedSelfie = existing.CheckOutSelfieKey;
        var shortDay = PunchRecorder.CheckOut(existing, now, capture, employee.Branch?.Timezone);
        _attendanceRepository.Update(existing);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (replacedSelfie != null)
        {
            await _storage.DeleteAsync(replacedSelfie, cancellationToken);
        }

        var dto = _mapper.Map<AttendanceRecordDto>(existing);
        return ApiResponse<AttendanceRecordDto>.Success(dto, PunchRecorder.CheckOutMessage(existing, shortDay));
    }
}
