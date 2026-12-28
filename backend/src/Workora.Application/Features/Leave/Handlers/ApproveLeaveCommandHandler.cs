using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="ApproveLeaveCommand"/>.
/// </summary>
public class ApproveLeaveCommandHandler : IRequestHandler<ApproveLeaveCommand, ApiResponse<LeaveRequestDto>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveYears _leaveYears;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApproveLeaveCommandHandler"/> class.
    /// </summary>
    public ApproveLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ILeaveBalanceRepository leaveBalanceRepository, ILeaveYears leaveYears,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        INotifier notifier,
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
        _notifier = notifier;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveRequestDto>> Handle(ApproveLeaveCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetWithDetailsAsync(await _ids.IdOrNoMatchAsync<LeaveRequest>(request.Id, cancellationToken), cancellationToken);
        if (leaveRequest == null)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.RequestNotFound);
        }

        if (leaveRequest.Status != LeaveRequestStatus.PendingManagerApproval &&
            leaveRequest.Status != LeaveRequestStatus.PendingHrApproval)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.OnlyPendingCanBeApproved);
        }

        var reviewer = await LeaveReviewer.ResolveAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (reviewer.IsOwn(leaveRequest))
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.YouCannotApproveOrRejectYour);
        }

        if (!reviewer.CanDecide(leaveRequest))
        {
            return ApiResponse<LeaveRequestDto>.Fail(leaveRequest.Status == LeaveRequestStatus.PendingHrApproval
                ? LeaveMessages.OnlyHrCanDecideNow
                : LeaveMessages.OnlyTheirManagerOrHr);
        }

        // 0 means the approver has no employee record (for example an HR admin account).
        var approverEmpId = reviewer.EmployeeId ?? 0;
        var role = leaveRequest.Status == LeaveRequestStatus.PendingHrApproval ? LeaveApprovalRoles.Hr : LeaveApprovalRoles.Manager;

        var requiresSecondStage = leaveRequest.LeaveType?.RequiresHrApproval ?? false;
        leaveRequest.Approve(approverEmpId, role, requiresSecondStage, request.Comments);

        if (leaveRequest.Status == LeaveRequestStatus.Approved)
        {
            var year = (await _leaveYears.ForCompanyAsync(leaveRequest.LeaveType?.CompanyId ?? leaveRequest.Employee?.CompanyId ?? 0, cancellationToken)).KeyOf(leaveRequest.StartDate);
            var balance = await _leaveBalanceRepository.GetBalanceAsync(leaveRequest.EmployeeId, leaveRequest.LeaveTypeId, year, cancellationToken);
            if (balance != null)
            {
                balance.ApplyApproval(leaveRequest.DaysCount);
            }
        }

        var typeName = leaveRequest.LeaveType?.Name;
        var final = leaveRequest.Status == LeaveRequestStatus.Approved;
        await _notifier.NotifyAsync(NotificationRecipients.Employees(leaveRequest.EmployeeId),
            NotificationTexts.LeaveApproved(typeName, leaveRequest.StartDate, leaveRequest.EndDate, final), cancellationToken);
        if (!final && leaveRequest.Employee != null)
        {
            await _notifier.NotifyAsync(NotificationRecipients.PermissionHolders(PolicyNames.Leave.Manage, leaveRequest.Employee.CompanyId),
                NotificationTexts.LeaveWaitingHr($"{leaveRequest.Employee.FirstName} {leaveRequest.Employee.LastName}".Trim(), typeName,
                    leaveRequest.StartDate, leaveRequest.EndDate), cancellationToken);
        }

        _leaveRequestRepository.Update(leaveRequest);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await _mapper.ToDtoAsync(leaveRequest, _ids, cancellationToken);
        return ApiResponse<LeaveRequestDto>.Success(dto, LeaveMessages.Approved);
    }
}
