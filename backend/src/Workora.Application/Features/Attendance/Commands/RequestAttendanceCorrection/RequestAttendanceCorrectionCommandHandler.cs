using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Commands.RequestAttendanceCorrection;

/// <summary>
/// Handler for <see cref="RequestAttendanceCorrectionCommand"/>. Employees may only ask to correct their own records,
/// and only one request per record can wait for a decision.
/// </summary>
public class RequestAttendanceCorrectionCommandHandler : IRequestHandler<RequestAttendanceCorrectionCommand, ApiResponse<bool>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="RequestAttendanceCorrectionCommandHandler"/> class.
    /// </summary>
    public RequestAttendanceCorrectionCommandHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(RequestAttendanceCorrectionCommand request, CancellationToken ct)
    {
        var user = _currentUserService.UserId.HasValue
            ? await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, ct)
            : null;
        var employee = user != null ? await _employeeRepository.GetByUserIdAsync(user.Id, ct) : null;
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        var found = await _attendanceRepository.GetByIdAsync(request.AttendanceRecordId, ct);
        if (found == null || found.EmployeeId != employee.Id)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.AttendanceNotFound.GetDescription());
        }

        var record = await _attendanceRepository.GetByDateAsync(found.EmployeeId, found.AttendanceDate, ct);
        if (record != null && record.Corrections.Any(c => c.Status == CorrectionStatus.Pending))
        {
            return ApiResponse<bool>.Fail("A correction for this day is already waiting for a decision.");
        }

        var correction = AttendanceCorrection.Create(
            request.AttendanceRecordId,
            request.RequestedCheckInTime,
            request.RequestedCheckOutTime,
            request.Reason);

        await _attendanceRepository.AddCorrectionAsync(correction, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ApiResponse<bool>.Success(true, ResponseMessage.AttendanceCorrectionRequested.GetDescription());
    }
}
