using AutoMapper;
using MediatR;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="GetAttendanceHistoryQueryHandler"/> class.
    /// </summary>
    public GetAttendanceHistoryQueryHandler(IAttendanceRepository attendanceRepository, IEmployeeRepository employeeRepository, IMapper mapper)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<AttendanceRecordDto>>> Handle(GetAttendanceHistoryQuery request, CancellationToken cancellationToken)
    {
        // The employee lookup applies the company filter, so another company's records stay hidden.
        if (await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken) == null)
        {
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        if (request.EndDate < request.StartDate || request.EndDate.DayNumber - request.StartDate.DayNumber > 366)
        {
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail("Choose a date range of up to one year.");
        }

        var records = await _attendanceRepository.GetHistoryAsync(request.EmployeeId, request.StartDate, request.EndDate, cancellationToken);
        var dtos = _mapper.Map<IReadOnlyList<AttendanceRecordDto>>(records);
        return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Success(dtos);
    }
}
