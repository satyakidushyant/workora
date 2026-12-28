using AutoMapper;
using MediatR;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="MarkAttendanceCommand"/>.
/// </summary>
public class MarkAttendanceCommandHandler : IRequestHandler<MarkAttendanceCommand, ApiResponse<AttendanceRecordDto>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IShiftRepository _shiftRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="MarkAttendanceCommandHandler"/> class.
    /// </summary>
    public MarkAttendanceCommandHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IShiftRepository shiftRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _shiftRepository = shiftRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AttendanceRecordDto>> Handle(MarkAttendanceCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(EmployeeMessages.NotFound);
        }

        if (request.Date < employee.HireDate)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(string.Format(AttendanceMessages.EmployeeJoinedOnFormat, employee.HireDate));
        }

        if (employee.TerminationDate.HasValue && request.Date > employee.TerminationDate.Value)
        {
            return ApiResponse<AttendanceRecordDto>.Fail(string.Format(AttendanceMessages.EmployeesLastWorkingDayWasFormat, employee.TerminationDate));
        }

        var remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        var assignment = await _shiftRepository.GetActiveAssignmentAsync(employee.Id, request.Date, cancellationToken);
        var record = await _attendanceRepository.GetByDateAsync(employee.Id, request.Date, cancellationToken);
        if (record == null)
        {
            record = AttendanceRecord.Create(employee.Id, request.Date, null, null, request.Status, 0, 0, assignment?.ShiftId, remarks);
            await _attendanceRepository.AddAsync(record, cancellationToken);
        }
        else
        {
            if (!record.ShiftId.HasValue && assignment != null)
            {
                record.SetShift(assignment.ShiftId);
            }

            record.SetRemarks(remarks);
            _attendanceRepository.Update(record);
        }

        var expectedHours = (record.Shift ?? assignment?.Shift)?.ExpectedWorkHours ?? 8.0m;
        record.ApplyCorrection(request.CheckInTime, request.CheckOutTime, request.Status, expectedHours);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<AttendanceRecordDto>.Success(_mapper.ToDto(record, employee.Uuid), AttendanceMessages.AttendanceSaved);
    }
}
