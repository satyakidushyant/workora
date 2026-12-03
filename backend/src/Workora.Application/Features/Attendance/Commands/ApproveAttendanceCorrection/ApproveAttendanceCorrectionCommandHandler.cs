using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Attendance.DTOs;
namespace Workora.Application.Features.Attendance.Commands.ApproveAttendanceCorrection;

/// <summary>
/// Handler for <see cref="ApproveAttendanceCorrectionCommand"/>.
/// </summary>
public class ApproveAttendanceCorrectionCommandHandler : IRequestHandler<ApproveAttendanceCorrectionCommand, ApiResponse<bool>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApproveAttendanceCorrectionCommandHandler"/> class.
    /// </summary>
    public ApproveAttendanceCorrectionCommandHandler(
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
    public async Task<ApiResponse<bool>> Handle(ApproveAttendanceCorrectionCommand request, CancellationToken cancellationToken)
    {
        var correction = await _attendanceRepository.GetCorrectionByIdAsync(request.Id, cancellationToken);
        if (correction == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.AttendanceCorrectionNotFound.GetDescription());
        }

        if (correction.Status != CorrectionStatus.Pending)
        {
            return ApiResponse<bool>.Fail("This request has already been decided.");
        }

        int? approverEmployeeId = null;
        if (_currentUserService.UserId.HasValue)
        {
            var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken);
            if (user != null)
            {
                var approverEmp = await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken);
                if (approverEmp != null)
                {
                    approverEmployeeId = approverEmp.Id;
                }
            }
        }

        correction.Approve(approverEmployeeId, request.Remarks);

        if (correction.AttendanceRecord != null)
        {
            var newIn = correction.RequestedCheckInTime ?? correction.AttendanceRecord.CheckInTime;
            var newOut = correction.RequestedCheckOutTime ?? correction.AttendanceRecord.CheckOutTime;
            if (newIn.HasValue && newOut.HasValue && newOut.Value <= newIn.Value)
            {
                return ApiResponse<bool>.Fail("The corrected check-out would be before the check-in.");
            }

            // A corrected day counts as worked; keep Late / Half day when the record already says so.
            var status = correction.AttendanceRecord.Status is AttendanceStatus.Late or AttendanceStatus.HalfDay
                ? correction.AttendanceRecord.Status
                : AttendanceStatus.Present;
            var expectedHours = correction.AttendanceRecord.Shift?.ExpectedWorkHours ?? 8.0m;
            correction.AttendanceRecord.ApplyCorrection(newIn, newOut, status, expectedHours);
            _attendanceRepository.Update(correction.AttendanceRecord);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, ResponseMessage.AttendanceCorrectionApproved.GetDescription());
    }
}
