using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Common.Security;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries.GetAttendanceSummary;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries.GetMyAttendance;

/// <summary>
/// The signed-in employee's own attendance records in a date range (up to one year).
/// </summary>
public record GetMyAttendanceQuery(DateOnly StartDate, DateOnly EndDate) : IRequest<ApiResponse<IReadOnlyList<AttendanceRecordDto>>>;

/// <summary>
/// The signed-in employee's own month summary.
/// </summary>
public record GetMyAttendanceSummaryQuery(int Year, int Month) : IRequest<ApiResponse<AttendanceSummaryDto>>;

/// <summary>
/// The signed-in employee's own correction requests, newest first.
/// </summary>
public record GetMyCorrectionsQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<AttendanceCorrectionDto>>>
{
    /// <summary>
    /// Optional status filter.
    /// </summary>
    public CorrectionStatus? Status { get; init; }
}

/// <summary>
/// Handles the "my attendance" queries. Every query is limited to the caller's own employee record.
/// </summary>
public class GetMyAttendanceQueryHandler :
    IRequestHandler<GetMyAttendanceQuery, ApiResponse<IReadOnlyList<AttendanceRecordDto>>>,
    IRequestHandler<GetMyAttendanceSummaryQuery, ApiResponse<AttendanceSummaryDto>>,
    IRequestHandler<GetMyCorrectionsQuery, ApiResponse<PagedResponse<AttendanceCorrectionDto>>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISender _sender;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyAttendanceQueryHandler"/> class.
    /// </summary>
    public GetMyAttendanceQueryHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        ISender sender,
        IMapper mapper)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _sender = sender;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<AttendanceRecordDto>>> Handle(GetMyAttendanceQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail(ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        if (request.EndDate < request.StartDate || request.EndDate.DayNumber - request.StartDate.DayNumber > 366)
        {
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail("Choose a date range of up to one year.");
        }

        var records = await _attendanceRepository.GetHistoryAsync(employee.Id, request.StartDate, request.EndDate, cancellationToken);
        return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Success(_mapper.Map<IReadOnlyList<AttendanceRecordDto>>(records));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AttendanceSummaryDto>> Handle(GetMyAttendanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<AttendanceSummaryDto>.Fail(ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        if (request.Month is < 1 or > 12 || request.Year is < 2000 or > 2100)
        {
            return ApiResponse<AttendanceSummaryDto>.Fail("Choose a valid month.");
        }

        return await _sender.Send(new GetAttendanceSummaryQuery(employee.Id, request.Month, request.Year), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<AttendanceCorrectionDto>>> Handle(GetMyCorrectionsQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<PagedResponse<AttendanceCorrectionDto>>.Success(
                new PagedResponse<AttendanceCorrectionDto>([], 0, request.PageNumber, request.PageSize),
                ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        var items = await _attendanceRepository.GetCorrectionsPagedAsync(request.PageNumber, request.PageSize, request.Status, null, employee.Id, cancellationToken);
        var total = await _attendanceRepository.GetCorrectionsCountAsync(request.Status, null, employee.Id, cancellationToken);
        return ApiResponse<PagedResponse<AttendanceCorrectionDto>>.Success(
            new PagedResponse<AttendanceCorrectionDto>(_mapper.Map<IReadOnlyList<AttendanceCorrectionDto>>(items), total, request.PageNumber, request.PageSize));
    }
}
