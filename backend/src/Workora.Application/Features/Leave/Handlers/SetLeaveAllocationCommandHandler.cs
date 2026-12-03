using MediatR;
using Workora.Application.Features.Leave.Commands;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="SetLeaveAllocationCommand"/>.
/// </summary>
public class SetLeaveAllocationCommandHandler : IRequestHandler<SetLeaveAllocationCommand, ApiResponse<LeaveBalanceDto>>
{
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetLeaveAllocationCommandHandler"/> class.
    /// </summary>
    public SetLeaveAllocationCommandHandler(
        ILeaveBalanceRepository leaveBalanceRepository,
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork)
    {
        _leaveBalanceRepository = leaveBalanceRepository;
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<LeaveBalanceDto>> Handle(SetLeaveAllocationCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<LeaveBalanceDto>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        var leaveType = await _leaveRequestRepository.GetLeaveTypeByIdAsync(request.LeaveTypeId, cancellationToken);
        if (leaveType == null || leaveType.CompanyId != employee.CompanyId)
        {
            return ApiResponse<LeaveBalanceDto>.Fail(ResponseMessage.LeaveTypeNotFound.GetDescription());
        }

        var balance = await _leaveBalanceRepository.GetBalanceAsync(employee.Id, leaveType.Id, request.Year, cancellationToken);
        if (balance == null)
        {
            balance = LeaveBalance.Create(employee.Id, leaveType.Id, request.Year, request.AllocatedDays);
            await _leaveBalanceRepository.AddAsync(balance, cancellationToken);
        }
        else
        {
            var committed = balance.UsedDays + balance.PendingDays;
            if (request.AllocatedDays < committed && !leaveType.AllowNegativeBalance)
            {
                var message = $"{committed:0.##} day(s) are already used or pending. Allocate at least that many.";
                return ApiResponse<LeaveBalanceDto>.Fail(message, [new FieldError("AllocatedDays", message)]);
            }

            balance.SetAllocation(request.AllocatedDays);
            _leaveBalanceRepository.Update(balance);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new LeaveBalanceDto(balance.Id, employee.Id, leaveType.Id, leaveType.Name, leaveType.Code, balance.Year,
            balance.AllocatedDays, balance.UsedDays, balance.PendingDays, balance.AvailableDays);
        return ApiResponse<LeaveBalanceDto>.Success(dto, "Leave allocation saved.");
    }
}
