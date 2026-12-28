using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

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
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyAttendanceQueryHandler"/> class.
    /// </summary>
    public GetMyAttendanceQueryHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        ISender sender,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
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
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail(EmployeeMessages.NoEmployeeLinkedToUser);
        }

        if (request.EndDate < request.StartDate || request.EndDate.DayNumber - request.StartDate.DayNumber > 366)
        {
            return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Fail(AttendanceMessages.ChooseDateRangeOfUpTo);
        }

        var records = await _attendanceRepository.GetHistoryAsync(employee.Id, request.StartDate, request.EndDate, cancellationToken);
        return ApiResponse<IReadOnlyList<AttendanceRecordDto>>.Success(_mapper.ToDtos(records, employee.Uuid));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AttendanceSummaryDto>> Handle(GetMyAttendanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<AttendanceSummaryDto>.Fail(EmployeeMessages.NoEmployeeLinkedToUser);
        }

        if (request.Month is < 1 or > 12 || request.Year is < 2000 or > 2100)
        {
            return ApiResponse<AttendanceSummaryDto>.Fail(AttendanceMessages.ChooseValidMonth);
        }

        return await _sender.Send(new GetAttendanceSummaryQuery(employee.Uuid, request.Month, request.Year), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<AttendanceCorrectionDto>>> Handle(GetMyCorrectionsQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<PagedResponse<AttendanceCorrectionDto>>.Success(
                new PagedResponse<AttendanceCorrectionDto>([], 0, request.PageNumber, request.PageSize),
                EmployeeMessages.NoEmployeeLinkedToUser);
        }

        var items = await _attendanceRepository.GetCorrectionsPagedAsync(request.PageNumber, request.PageSize, request.Status, null, employee.Id, cancellationToken: cancellationToken);
        var total = await _attendanceRepository.GetCorrectionsCountAsync(request.Status, null, employee.Id, cancellationToken: cancellationToken);
        return ApiResponse<PagedResponse<AttendanceCorrectionDto>>.Success(
            new PagedResponse<AttendanceCorrectionDto>(await _mapper.ToDtosAsync(items, _ids, cancellationToken), total, request.PageNumber, request.PageSize));
    }
}
