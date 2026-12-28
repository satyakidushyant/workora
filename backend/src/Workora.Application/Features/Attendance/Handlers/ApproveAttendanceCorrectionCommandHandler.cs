using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Notifications.Common;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="ApproveAttendanceCorrectionCommand"/>. The employee's manager approves a pending request; when the company
/// has HR confirm corrections the request then waits for HR, otherwise the attendance is corrected. HR approves any open request
/// and the attendance is corrected (FR-19.2).
/// </summary>
public class ApproveAttendanceCorrectionCommandHandler : IRequestHandler<ApproveAttendanceCorrectionCommand, ApiResponse<bool>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ICorrectionReviewerResolver _reviewers;
    private readonly ITenantContext _tenant;
    private readonly ICompanySettings _settings;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApproveAttendanceCorrectionCommandHandler"/> class.
    /// </summary>
    public ApproveAttendanceCorrectionCommandHandler(
        IAttendanceRepository attendanceRepository,
        ICorrectionReviewerResolver reviewers,
        ITenantContext tenant,
        ICompanySettings settings,
        INotifier notifier,
        IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _attendanceRepository = attendanceRepository;
        _reviewers = reviewers;
        _tenant = tenant;
        _settings = settings;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(ApproveAttendanceCorrectionCommand request, CancellationToken cancellationToken)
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
        var record = correction.AttendanceRecord;
        var day = record.AttendanceDate;
        var newIn = correction.RequestedCheckInTime ?? record.CheckInTime;
        var newOut = correction.RequestedCheckOutTime ?? record.CheckOutTime;
        if (newIn.HasValue && newOut.HasValue && newOut.Value <= newIn.Value)
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.CorrectedCheckOutWouldBeBefore);
        }

        var hrConfirms = await _settings.GetAsync(employee.CompanyId, CompanySettingCatalog.CorrectionHrApproval, cancellationToken) == 1m;
        if (!reviewer.IsHr && hrConfirms)
        {
            correction.ApproveByManager(reviewer.EmployeeId!.Value, remarks);
            var name = $"{employee.FirstName} {employee.LastName}".Trim();
            await _notifier.NotifyAsync(NotificationRecipients.Employees(employee.Id), NotificationTexts.CorrectionManagerApproved(day), cancellationToken);
            await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Attendance.Manage, employee.CompanyId),
                NotificationTexts.CorrectionWaitingHr(name, day), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, AttendanceMessages.CorrectionSentToHr);
        }

        correction.Approve(reviewer.EmployeeId, remarks);

        // A corrected day counts as worked; keep Late / Half day when the record already says so.
        var status = record.Status is AttendanceStatus.Late or AttendanceStatus.HalfDay ? record.Status : AttendanceStatus.Present;
        var expectedHours = record.Shift?.ExpectedWorkHours ?? 8.0m;
        record.ApplyCorrection(newIn, newOut, status, expectedHours, PunchMethod.Correction);
        var (lateMinutes, earlyMinutes) = ShiftTiming.For(day, record.CheckInTime, record.CheckOutTime, record.Shift, employee.Branch?.Timezone);
        record.SetTiming(lateMinutes, earlyMinutes);
        _attendanceRepository.Update(record);

        await _notifier.NotifyAsync(NotificationRecipients.Employees(employee.Id), NotificationTexts.CorrectionApproved(day), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, AttendanceMessages.CorrectionApproved);
    }
}
