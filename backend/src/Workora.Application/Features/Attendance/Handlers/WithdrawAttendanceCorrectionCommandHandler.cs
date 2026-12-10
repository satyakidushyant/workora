using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Attendance.Commands;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handles <see cref="WithdrawAttendanceCorrectionCommand"/>: only the employee's own request, and only while it waits for a decision.
/// </summary>
public sealed class WithdrawAttendanceCorrectionCommandHandler : IRequestHandler<WithdrawAttendanceCorrectionCommand, ApiResponse<bool>>
{
    private readonly IAttendanceRepository _attendance;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="WithdrawAttendanceCorrectionCommandHandler"/> class.
    /// </summary>
    public WithdrawAttendanceCorrectionCommandHandler(IAttendanceRepository repository, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _attendance = repository;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(WithdrawAttendanceCorrectionCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<bool>.Fail(error!);
        }

        var item = await _attendance.GetCorrectionByIdAsync(request.Id, cancellationToken);
        if (item == null || item.AttendanceRecord.EmployeeId != employee.Id)
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.CorrectionNotFound);
        }

        if (!item.IsOpen)
        {
            return ApiResponse<bool>.Fail(AttendanceMessages.OnlyPendingCorrectionCanBeWithdrawn);
        }

        item.Withdraw();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, AttendanceMessages.CorrectionWithdrawn);
    }
}
