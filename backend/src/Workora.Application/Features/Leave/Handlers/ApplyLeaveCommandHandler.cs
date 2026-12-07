using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Holidays.Common;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="ApplyLeaveCommand"/>.
/// </summary>
public class ApplyLeaveCommandHandler : IRequestHandler<ApplyLeaveCommand, ApiResponse<LeaveRequestDto>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveYears _leaveYears;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly IGenericRepository<SystemSetting> _settingRepository;
    private readonly IWeeklyOffPolicyRepository _weeklyOffPolicies;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplyLeaveCommandHandler"/> class.
    /// </summary>
    public ApplyLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        ILeaveBalanceRepository leaveBalanceRepository, ILeaveYears leaveYears,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        IHolidayRepository holidayRepository,
        IGenericRepository<SystemSetting> settingRepository,
        IWeeklyOffPolicyRepository weeklyOffPolicies,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        INotifier notifier,
        IMapper mapper)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _leaveBalanceRepository = leaveBalanceRepository;
        _leaveYears = leaveYears;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _holidayRepository = holidayRepository;
        _settingRepository = settingRepository;
        _weeklyOffPolicies = weeklyOffPolicies;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveRequestDto>> Handle(ApplyLeaveCommand request, CancellationToken cancellationToken)
    {
        var self = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);

        Employee? employee;
        if (request.EmployeeId.HasValue && request.EmployeeId.Value != self?.Id)
        {
            if (!_currentUserService.HasPermission(PolicyNames.Leave.Manage))
            {
                return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.YouCanOnlyApplyForYour);
            }

            employee = await _employeeRepository.GetByIdAsync(request.EmployeeId.Value, cancellationToken);
            if (employee == null)
            {
                return ApiResponse<LeaveRequestDto>.Fail(EmployeeMessages.NotFound);
            }
        }
        else
        {
            employee = self;
            if (employee == null)
            {
                return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.YourUserAccountIsNotLinked);
            }
        }

        if (request.StartDate < employee.HireDate)
        {
            return ApiResponse<LeaveRequestDto>.Fail(string.Format(LeaveMessages.LeaveCannotStartBeforeJoiningDateFormat, employee.HireDate));
        }

        if (employee.TerminationDate.HasValue && request.EndDate > employee.TerminationDate.Value)
        {
            return ApiResponse<LeaveRequestDto>.Fail(string.Format(LeaveMessages.LeaveCannotEndAfterLastWorkingFormat, employee.TerminationDate));
        }

        var leaveType = await _leaveRequestRepository.GetLeaveTypeByIdAsync(request.LeaveTypeId, cancellationToken);
        if (leaveType == null || leaveType.CompanyId != employee.CompanyId)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.TypeNotFound,
                [new FieldError("LeaveTypeId", LeaveMessages.TypeNotFound)]);
        }

        if (!leaveType.IsActive)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.ThisLeaveTypeIsNoLonger,
                [new FieldError("LeaveTypeId", LeaveMessages.ThisLeaveTypeIsNoLonger)]);
        }

        var leaveYear = await _leaveYears.ForCompanyAsync(employee.CompanyId, cancellationToken);
        var year = leaveYear.KeyOf(request.StartDate);
        if (leaveYear.KeyOf(request.EndDate) != year)
        {
            var message = string.Format(LeaveMessages.LeaveCannotCrossLeaveYearFormat, leaveYear.Name(year), leaveYear.End(year));
            return ApiResponse<LeaveRequestDto>.Fail(message, [new FieldError("EndDate", message)]);
        }

        var holidays = (await _holidayRepository.GetHolidaysAsync(request.StartDate.Year, employee.BranchId, employee.CompanyId, cancellationToken)).ToList();
        if (request.EndDate.Year != request.StartDate.Year)
        {
            holidays.AddRange(await _holidayRepository.GetHolidaysAsync(request.EndDate.Year, employee.BranchId, employee.CompanyId, cancellationToken));
        }

        var (weeklyOff, _) = await WeeklyOffResolver.ResolveAsync(_settingRepository, _weeklyOffPolicies, employee.CompanyId, employee.BranchId, cancellationToken);
        var days = LeaveDays.Count(request.StartDate, request.EndDate, request.HalfDay, holidays.Select(h => h.Date).ToHashSet(), weeklyOff);
        if (days <= 0)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.SelectedDatesAreAllWeeklyOffs);
        }

        var hasOverlap = await _leaveRequestRepository.HasOverlappingLeaveAsync(employee.Id, request.StartDate, request.EndDate, null, cancellationToken);
        if (hasOverlap)
        {
            return ApiResponse<LeaveRequestDto>.Fail(LeaveMessages.AlreadyRequestedForRange);
        }

        var balance = await _leaveBalanceRepository.GetBalanceAsync(employee.Id, request.LeaveTypeId, year, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var available = balance?.AvailableDays ?? LeaveAccrual.Opening(leaveType, year, today, leaveYear);
        if (!leaveType.AllowNegativeBalance && available < days)
        {
            return ApiResponse<LeaveRequestDto>.Fail(
                string.Format(LeaveMessages.AvailableDaySRequestedFormat, LeaveMessages.InsufficientLeaveBalance, available, days));
        }

        if (balance == null)
        {
            balance = LeaveAccrual.NewBalance(employee.Id, leaveType, year, today, leaveYear);
            await _leaveBalanceRepository.AddAsync(balance, cancellationToken);
        }

        balance.ReserveDays(days);

        var leaveRequest = LeaveRequest.Create(
            employee.Id,
            request.LeaveTypeId,
            request.StartDate,
            request.EndDate,
            days,
            request.Reason.Trim());

        await _leaveRequestRepository.AddAsync(leaveRequest, cancellationToken);
        await _notifier.NotifyAsync(NotificationRecipients.Approvers(PolicyNames.Leave.Approve, employee.CompanyId, employee.ManagerId),
            NotificationTexts.LeaveApplied($"{employee.FirstName} {employee.LastName}".Trim(), leaveType.Name, request.StartDate, request.EndDate, days),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var loaded = await _leaveRequestRepository.GetWithDetailsAsync(leaveRequest.Id, cancellationToken);
        var dto = _mapper.Map<LeaveRequestDto>(loaded ?? leaveRequest);
        return ApiResponse<LeaveRequestDto>.Success(dto, LeaveMessages.Applied);
    }
}
