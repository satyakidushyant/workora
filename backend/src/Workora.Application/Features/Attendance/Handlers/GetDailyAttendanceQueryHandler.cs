using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="GetDailyAttendanceQuery"/>.
/// </summary>
public class GetDailyAttendanceQueryHandler : IRequestHandler<GetDailyAttendanceQuery, ApiResponse<PagedResponse<DailyAttendanceRowDto>>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IShiftRepository _shiftRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDailyAttendanceQueryHandler"/> class.
    /// </summary>
    public GetDailyAttendanceQueryHandler(
        IEmployeeRepository employeeRepository,
        IAttendanceRepository attendanceRepository,
        IShiftRepository shiftRepository,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _currentUser = currentUser;
        _employeeRepository = employeeRepository;
        _attendanceRepository = attendanceRepository;
        _shiftRepository = shiftRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<DailyAttendanceRowDto>>> Handle(GetDailyAttendanceQuery request, CancellationToken cancellationToken)
    {
        var companyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);
        if (!companyId.HasValue)
        {
            return ApiResponse<PagedResponse<DailyAttendanceRowDto>>.Fail(AttendanceMessages.ChooseCompany);
        }

        if (request.Date == default)
        {
            return ApiResponse<PagedResponse<DailyAttendanceRowDto>>.Fail(AttendanceMessages.ChooseDate);
        }

        var (employees, total) = await _employeeRepository.GetWorkforceOnDateAsync(
            companyId.Value, request.Date, request.SearchTerm, await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken), request.PageNumber, request.PageSize, cancellationToken);

        var ids = employees.Select(e => e.Id).ToList();
        var records = (await _attendanceRepository.GetForEmployeesOnDateAsync(ids, request.Date, cancellationToken))
            .ToDictionary(r => r.EmployeeId);
        var shifts = (await _shiftRepository.GetAssignmentsOnDateAsync(ids, request.Date, cancellationToken))
            .GroupBy(a => a.EmployeeId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.EffectiveFrom).First().Shift.Name);

        var rows = employees.Select(e =>
        {
            records.TryGetValue(e.Id, out var record);
            shifts.TryGetValue(e.Id, out var scheduled);
            return new DailyAttendanceRowDto
            {
                EmployeeId = e.Id,
                EmployeeUuid = e.Uuid,
                EmployeeCode = e.EmployeeCode,
                EmployeeName = $"{e.FirstName} {e.LastName}".Trim(),
                DepartmentName = e.Department?.Name,
                ShiftName = record?.Shift?.Name ?? scheduled,
                RecordId = record?.Id,
                CheckInTime = record?.CheckInTime,
                CheckOutTime = record?.CheckOutTime,
                WorkingHours = record?.WorkingHours ?? 0,
                OvertimeHours = record?.OvertimeHours ?? 0,
                LateMinutes = record?.LateMinutes ?? 0,
                EarlyExitMinutes = record?.EarlyExitMinutes ?? 0,
                CheckInMethod = record?.CheckInMethod,
                CheckOutMethod = record?.CheckOutMethod,
                CheckInLatitude = record?.CheckInLatitude,
                CheckInLongitude = record?.CheckInLongitude,
                CheckInDistanceMeters = record?.CheckInDistanceMeters,
                CheckOutLatitude = record?.CheckOutLatitude,
                CheckOutLongitude = record?.CheckOutLongitude,
                CheckOutDistanceMeters = record?.CheckOutDistanceMeters,
                HasCheckInSelfie = record?.CheckInSelfieKey != null,
                HasCheckOutSelfie = record?.CheckOutSelfieKey != null,
                Status = record?.Status,
                Remarks = record?.Remarks,
            };
        }).ToList();

        if (!PunchPrivacy.SeesOthers(_currentUser))
        {
            rows.ForEach(PunchPrivacy.Hide);
        }

        var paged = new PagedResponse<DailyAttendanceRowDto>(rows, total, request.PageNumber, request.PageSize);
        return ApiResponse<PagedResponse<DailyAttendanceRowDto>>.Success(paged);
    }
}
