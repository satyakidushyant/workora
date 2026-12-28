using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="RejectAttendanceCorrectionCommand"/>: the employee's manager rejects a pending request, HR any open one.
/// </summary>
public class RejectAttendanceCorrectionCommandHandler : IRequestHandler<RejectAttendanceCorrectionCommand, ApiResponse<bool>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ICorrectionReviewerResolver _reviewers;
    private readonly ITenantContext _tenant;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="RejectAttendanceCorrectionCommandHandler"/> class.
    /// </summary>
    public RejectAttendanceCorrectionCommandHandler(
        IAttendanceRepository attendanceRepository,
        ICorrectionReviewerResolver reviewers,
        ITenantContext tenant,
        INotifier notifier,
        IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _attendanceRepository = attendanceRepository;
        _reviewers = reviewers;
        _tenant = tenant;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(RejectAttendanceCorrectionCommand request, CancellationToken cancellationToken)
    {
        var correction = await _attendanceRepository.GetCorrectionByIdAsync(await _ids.IdOrNoMatchAsync<AttendanceCorrection>(request.Id, cancellationToken), cancellationToken);
        var employee = correction?.AttendanceRecord?.Employee;
        if (correction == null || employee == null || !_tenant.AllowedCompanyIds.Contains(employee.CompanyId))
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.CorrectionNotFound);
        }

        if (!correction.IsOpen)
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.ThisRequestHasAlreadyBeenDecided);
        }

        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        if (reviewer.EmployeeId == employee.Id)
        {
            return ApiResponse<bool>.Fail(CommonMessages.CannotReviewOwnRequest);
        }

        if (!reviewer.CanDecide(correction))
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.CorrectionActionNotAllowed);
        }

        var remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();
        correction.Reject(reviewer.EmployeeId, remarks);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(employee.Id),
            NotificationTexts.CorrectionRejected(correction.AttendanceRecord.AttendanceDate, remarks), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, AttendanceMessages.CorrectionRejected);
    }
}
