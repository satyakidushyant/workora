using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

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
    public async Task<ApiResponse<bool>> Handle(RequestAttendanceCorrectionCommand request, CancellationToken cancellationToken)
    {
        var user = _currentUserService.UserId.HasValue
            ? await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken)
            : null;
        var employee = user != null ? await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken) : null;
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        var found = await _attendanceRepository.GetByIdAsync(request.AttendanceRecordId, cancellationToken);
        if (found == null || found.EmployeeId != employee.Id)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.AttendanceNotFound.GetDescription());
        }

        var record = await _attendanceRepository.GetByDateAsync(found.EmployeeId, found.AttendanceDate, cancellationToken);
        if (record != null && record.Corrections.Any(c => c.Status == CorrectionStatus.Pending))
        {
            return ApiResponse<bool>.Fail("A correction for this day is already waiting for a decision.");
        }

        var correction = AttendanceCorrection.Create(
            request.AttendanceRecordId,
            request.RequestedCheckInTime,
            request.RequestedCheckOutTime,
            request.Reason);

        await _attendanceRepository.AddCorrectionAsync(correction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.AttendanceCorrectionRequested.GetDescription());
    }
}
