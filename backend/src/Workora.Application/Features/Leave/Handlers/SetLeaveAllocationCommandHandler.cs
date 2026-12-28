using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="SetLeaveAllocationCommand"/>.
/// </summary>
public class SetLeaveAllocationCommandHandler : IRequestHandler<SetLeaveAllocationCommand, ApiResponse<LeaveBalanceDto>>
{
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveYears _leaveYears;
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetLeaveAllocationCommandHandler"/> class.
    /// </summary>
    public SetLeaveAllocationCommandHandler(
        ILeaveBalanceRepository leaveBalanceRepository, ILeaveYears leaveYears,
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _leaveBalanceRepository = leaveBalanceRepository;
        _leaveYears = leaveYears;
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveBalanceDto>> Handle(SetLeaveAllocationCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<LeaveBalanceDto>.Fail(EmployeeMessages.NotFound);
        }

        var leaveType = await _leaveRequestRepository.GetLeaveTypeByIdAsync(await _ids.IdOrNoMatchAsync<LeaveType>(request.LeaveTypeId, cancellationToken), cancellationToken);
        if (leaveType == null || leaveType.CompanyId != employee.CompanyId)
        {
            return ApiResponse<LeaveBalanceDto>.Fail(LeaveMessages.TypeNotFound);
        }

        var balance = await _leaveBalanceRepository.GetBalanceAsync(employee.Id, leaveType.Id, request.Year, cancellationToken);
        if (balance == null)
        {
            var months = leaveType.AccrualMethod == LeaveAccrualMethod.Monthly
                ? LeaveAccrual.MonthsCredited(request.Year, DateOnly.FromDateTime(DateTime.UtcNow), await _leaveYears.ForCompanyAsync(employee.CompanyId, cancellationToken))
                : 12;
            balance = LeaveBalance.Create(employee.Id, leaveType.Id, request.Year, request.AllocatedDays, accruedThroughMonth: months);
            await _leaveBalanceRepository.AddAsync(balance, cancellationToken);
        }
        else
        {
            var committed = balance.UsedDays + balance.PendingDays;
            if (request.AllocatedDays < committed && !leaveType.AllowNegativeBalance)
            {
                var message = string.Format(LeaveMessages.DaySAreAlreadyUsedOrFormat, committed);
                return ApiResponse<LeaveBalanceDto>.Fail(message, [new FieldError("AllocatedDays", message)]);
            }

            balance.SetAllocation(request.AllocatedDays);
            _leaveBalanceRepository.Update(balance);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new LeaveBalanceDto(balance.Uuid, employee.Uuid, leaveType.Uuid, leaveType.Name, leaveType.Code, balance.Year,
            balance.AllocatedDays, balance.UsedDays, balance.PendingDays, balance.AvailableDays)
        {
            CarriedForwardDays = balance.CarriedForwardDays ?? 0,
        };
        return ApiResponse<LeaveBalanceDto>.Success(dto, LeaveMessages.LeaveAllocationSaved);
    }
}
