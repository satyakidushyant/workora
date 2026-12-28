using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="CancelLeaveCommand"/>.
/// Employees can cancel their own pending leave, and approved leave that has not started.
/// Approvers can cancel any open or approved leave.
/// </summary>
public class CancelLeaveCommandHandler : IRequestHandler<CancelLeaveCommand, ApiResponse<LeaveRequestDto>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveYears _leaveYears;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CancelLeaveCommandHandler"/> class.
    /// </summary>
    public CancelLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ILeaveBalanceRepository leaveBalanceRepository, ILeaveYears leaveYears,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _leaveRequestRepository = leaveRequestRepository;
        _leaveBalanceRepository = leaveBalanceRepository;
        _leaveYears = leaveYears;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveRequestDto>> Handle(CancelLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetWithDetailsAsync(await _ids.IdOrNoMatchAsync<LeaveRequest>(request.Id, cancellationToken), cancellationToken);
        if (leaveRequest == null)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.RequestNotFound);
        }

        if (leaveRequest.Status == LeaveRequestStatus.Cancelled || leaveRequest.Status == LeaveRequestStatus.Rejected)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.RequestAlreadyClosed);
        }

        var reviewer = await LeaveReviewer.ResolveAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        var isOwner = reviewer.IsOwn(leaveRequest);
        var isApprover = reviewer.CanCancelFor(leaveRequest);
        var wasApproved = leaveRequest.Status == LeaveRequestStatus.Approved;

        if (!isOwner && !isApprover)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.YouCanOnlyCancelYourOwn);
        }

        if (!isApprover && wasApproved && leaveRequest.StartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.ThisLeaveHasAlreadyStartedAsk);
        }

        leaveRequest.Cancel();

        var balance = await _leaveBalanceRepository.GetBalanceAsync(leaveRequest.EmployeeId, leaveRequest.LeaveTypeId,
            (await _leaveYears.ForCompanyAsync(leaveRequest.LeaveType?.CompanyId ?? leaveRequest.Employee?.CompanyId ?? 0, cancellationToken)).KeyOf(leaveRequest.StartDate), cancellationToken);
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

        var dto = await _mapper.ToDtoAsync(leaveRequest, _ids, cancellationToken);
        return ApiResponse<LeaveRequestDto>.Success(dto, LeaveMessages.Cancelled);
    }
}
