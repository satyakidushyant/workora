using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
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
    private readonly INotifier _notifier;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="RequestAttendanceCorrectionCommandHandler"/> class.
    /// </summary>
    public RequestAttendanceCorrectionCommandHandler(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        INotifier notifier, IEntityIdResolver ids)
    {
        _ids = ids;
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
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
            return ApiResponse<bool>.Fail(EmployeeMessages.NoEmployeeLinkedToUser);
        }

        var found = await _attendanceRepository.GetByIdAsync(await _ids.IdOrNoMatchAsync<AttendanceRecord>(request.AttendanceRecordId, cancellationToken), cancellationToken);
        if (found == null || found.EmployeeId != employee.Id)
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.NotFound);
        }

        var record = await _attendanceRepository.GetByDateAsync(found.EmployeeId, found.AttendanceDate, cancellationToken);
        if (record != null && record.Corrections.Any(c => c.IsOpen))
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.CorrectionForThisDayIsAlready);
        }

        var correction = AttendanceCorrection.Create(
            found.Id,
            request.RequestedCheckInTime,
            request.RequestedCheckOutTime,
            request.Reason);

        await _attendanceRepository.AddCorrectionAsync(correction, cancellationToken);
        await _notifier.NotifyAsync(NotificationRecipients.Approvers(PolicyNames.Attendance.Approve, employee.CompanyId, employee.ManagerId),
            NotificationTexts.CorrectionRequested($"{employee.FirstName} {employee.LastName}".Trim(), found.AttendanceDate), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, AttendanceMessages.CorrectionRequested);
    }
}
