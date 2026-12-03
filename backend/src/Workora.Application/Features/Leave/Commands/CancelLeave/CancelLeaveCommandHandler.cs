using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Commands.CancelLeave;

/// <summary>
/// Handler for <see cref="CancelLeaveCommand"/>.
/// Employees can cancel their own pending leave, and approved leave that has not started.
/// Approvers can cancel any open or approved leave.
/// </summary>
public class CancelLeaveCommandHandler : IRequestHandler<CancelLeaveCommand, ApiResponse<LeaveRequestDto>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CancelLeaveCommandHandler"/> class.
    /// </summary>
    public CancelLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ILeaveBalanceRepository leaveBalanceRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _leaveBalanceRepository = leaveBalanceRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveRequestDto>> Handle(CancelLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (leaveRequest == null)
        {
            return ApiResponse<LeaveRequestDto>.Fail(ResponseMessage.LeaveRequestNotFound.GetDescription());
        }

        if (leaveRequest.Status == LeaveRequestStatus.Cancelled || leaveRequest.Status == LeaveRequestStatus.Rejected)
        {
            return ApiResponse<LeaveRequestDto>.Fail(ResponseMessage.LeaveRequestAlreadyClosed.GetDescription());
        }

        var self = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        var isOwner = self != null && self.Id == leaveRequest.EmployeeId;
        var isApprover = _currentUserService.HasPermission("leave.approve") || _currentUserService.HasPermission("leave.manage");
        var wasApproved = leaveRequest.Status == LeaveRequestStatus.Approved;

        if (!isOwner && !isApprover)
        {
            return ApiResponse<LeaveRequestDto>.Fail("You can only cancel your own leave requests.");
        }

        if (!isApprover && wasApproved && leaveRequest.StartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return ApiResponse<LeaveRequestDto>.Fail("This leave has already started. Ask an approver to cancel it.");
        }

        leaveRequest.Cancel();

        var balance = await _leaveBalanceRepository.GetBalanceAsync(leaveRequest.EmployeeId, leaveRequest.LeaveTypeId, leaveRequest.StartDate.Year, cancellationToken);
        if (balance != null)
        {
            if (wasApproved)
            {
                balance.RefundUsedDays(leaveRequest.DaysCount);
            }
            else
            {
                balance.ReleaseDays(leaveRequest.DaysCount);
            }
        }

        _leaveRequestRepository.Update(leaveRequest);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<LeaveRequestDto>(leaveRequest);
        return ApiResponse<LeaveRequestDto>.Success(dto, ResponseMessage.LeaveCancelled.GetDescription());
    }
}
