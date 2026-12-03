using MediatR;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="GetLeaveBalancesQuery"/>.
/// </summary>
public class GetLeaveBalancesQueryHandler : IRequestHandler<GetLeaveBalancesQuery, ApiResponse<IReadOnlyList<LeaveBalanceDto>>>
{
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveBalancesQueryHandler"/> class.
    /// </summary>
    public GetLeaveBalancesQueryHandler(
        ILeaveBalanceRepository leaveBalanceRepository,
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository)
    {
        _leaveBalanceRepository = leaveBalanceRepository;
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LeaveBalanceDto>>> Handle(GetLeaveBalancesQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<LeaveBalanceDto>>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        var year = request.Year > 0 ? request.Year : DateTime.UtcNow.Year;
        var types = await _leaveRequestRepository.GetLeaveTypesAsync(employee.CompanyId, cancellationToken);
        var balances = await _leaveBalanceRepository.GetBalancesAsync(employee.Id, year, cancellationToken);
        return ApiResponse<IReadOnlyList<LeaveBalanceDto>>.Success(LeaveBalanceView.Build(employee.Id, year, types, balances));
    }
}
