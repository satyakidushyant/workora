using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="GetTodayAttendanceStatusQuery"/>.
/// </summary>
public class GetTodayAttendanceStatusQueryHandler : IRequestHandler<GetTodayAttendanceStatusQuery, ApiResponse<AttendanceRecordDto?>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetTodayAttendanceStatusQueryHandler"/> class.
    /// </summary>
    public GetTodayAttendanceStatusQueryHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IMapper mapper)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AttendanceRecordDto?>> Handle(GetTodayAttendanceStatusQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId == null)
        {
            return ApiResponse<AttendanceRecordDto?>.Fail(ResponseMessage.UserContextUnavailable.GetDescription());
        }

        var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken);
        if (user == null)
        {
            return ApiResponse<AttendanceRecordDto?>.Fail(ResponseMessage.UserNotFound.GetDescription());
        }

        var employee = await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<AttendanceRecordDto?>.Fail(ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        var (today, _) = AttendanceClock.Local(DateTimeOffset.UtcNow, employee.Branch?.Timezone);
        var record = await _attendanceRepository.GetByDateAsync(employee.Id, today, cancellationToken);
        if (record == null)
        {
            // Still on last night's shift: show that record so the employee can check out.
            var yesterday = await _attendanceRepository.GetByDateAsync(employee.Id, today.AddDays(-1), cancellationToken);
            if (yesterday is { CheckInTime: not null, CheckOutTime: null } && yesterday.Shift?.SpansMidnight == true)
            {
                record = yesterday;
            }
        }
        var dto = record != null ? _mapper.Map<AttendanceRecordDto>(record) : null;

        return ApiResponse<AttendanceRecordDto?>.Success(dto);
    }
}
