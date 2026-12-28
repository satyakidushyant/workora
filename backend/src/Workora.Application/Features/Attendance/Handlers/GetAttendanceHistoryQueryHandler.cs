using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="GetAttendanceHistoryQuery"/>.
/// </summary>
public class GetAttendanceHistoryQueryHandler : IRequestHandler<GetAttendanceHistoryQuery, ApiResponse<IReadOnlyList<AttendanceRecordDto>>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetAttendanceHistoryQueryHandler"/> class.
    /// </summary>
    public GetAttendanceHistoryQueryHandler(IAttendanceRepository attendanceRepository, IEmployeeRepository employeeRepository, IMapper mapper,
        ICurrentUserService currentUser)
    {
        _currentUser = currentUser;
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<AttendanceRecordDto>>> Handle(GetAttendanceHistoryQuery request, CancellationToken cancellationToken)
    {
        // The employee lookup applies the company filter, so another company's records stay hidden.
        var employee = await _employeeRepository.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail(EmployeeMessages.NotFound);
        }

        if (request.EndDate < request.StartDate || request.EndDate.DayNumber - request.StartDate.DayNumber > 366)
        {
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail(AttendanceMessages.ChooseDateRangeOfUpTo);
        }

        var records = await _attendanceRepository.GetHistoryAsync(employee.Id, request.StartDate, request.EndDate, cancellationToken);
        var dtos = _mapper.ToDtos(records, employee.Uuid);
        if (!PunchPrivacy.SeesOthers(_currentUser))
        {
            foreach (var dto in dtos) PunchPrivacy.Hide(dto);
        }

        return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Success(dtos);
    }
}
