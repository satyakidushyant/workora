using MediatR;
using Workora.Application.Features.Attendance.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.ValueObjects;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="BulkImportAttendanceCommand"/>.
/// </summary>
public class BulkImportAttendanceCommandHandler : IRequestHandler<BulkImportAttendanceCommand, ApiResponse<int>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="BulkImportAttendanceCommandHandler"/> class.
    /// </summary>
    public BulkImportAttendanceCommandHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<int>> Handle(BulkImportAttendanceCommand request, CancellationToken cancellationToken)
    {
        var importedCount = 0;
        var newRecords = new List<AttendanceRecord>();

        foreach (var item in request.Records)
        {
            var employee = await _employeeRepository.GetByCodeAsync(item.EmployeeCode, cancellationToken);
            if (employee == null) continue;

            var existing = await _attendanceRepository.GetByDateAsync(employee.Id, item.AttendanceDate, cancellationToken);
            if (existing != null)
            {
                if (item.CheckInTime.HasValue)
                {
                    existing.CheckIn(item.CheckInTime.Value, AttendanceStatus.Present);
                    existing.CaptureCheckIn(new PunchCapture(PunchMethod.Import));
                }
                if (item.CheckOutTime.HasValue)
                {
                    existing.CheckOut(item.CheckOutTime.Value, 8.0m);
                    existing.CaptureCheckOut(new PunchCapture(PunchMethod.Import));
                }
                _attendanceRepository.Update(existing);
            }
            else
            {
                var record = AttendanceRecord.Create(
                    employee.Id,
                    item.AttendanceDate,
                    item.CheckInTime,
                    item.CheckOutTime,
                    AttendanceStatus.Present,
                    0,
                    0,
                    null,
                    item.Remarks);

                if (item.CheckInTime.HasValue && item.CheckOutTime.HasValue)
                {
                    record.CheckOut(item.CheckOutTime.Value, 8.0m);
                }

                if (item.CheckInTime.HasValue) record.CaptureCheckIn(new PunchCapture(PunchMethod.Import));
                if (item.CheckOutTime.HasValue) record.CaptureCheckOut(new PunchCapture(PunchMethod.Import));

                newRecords.Add(record);
            }
            importedCount++;
        }

        if (newRecords.Count > 0)
        {
            await _attendanceRepository.BulkAddAsync(newRecords, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<int>.Success(importedCount, AttendanceMessages.BulkImported);
    }
}
