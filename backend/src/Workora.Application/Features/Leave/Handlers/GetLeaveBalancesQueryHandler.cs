using MediatR;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="GetLeaveBalancesQuery"/>.
/// </summary>
public class GetLeaveBalancesQueryHandler : IRequestHandler<GetLeaveBalancesQuery, ApiResponse<IReadOnlyList<LeaveBalanceDto>>>
{
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveYears _leaveYears;
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetLeaveBalancesQueryHandler"/> class.
    /// </summary>
    public GetLeaveBalancesQueryHandler(
        ILeaveBalanceRepository leaveBalanceRepository, ILeaveYears leaveYears,
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository)
    {
        _leaveBalanceRepository = leaveBalanceRepository;
        _leaveYears = leaveYears;
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LeaveBalanceDto>>> Handle(GetLeaveBalancesQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByUuidAsync(request.EmployeeId, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<LeaveBalanceDto>>.Fail(EmployeeMessages.NotFound);
        }

        var leaveYear = await _leaveYears.ForCompanyAsync(employee.CompanyId, cancellationToken);
        var year = request.Year > 0 ? request.Year : leaveYear.KeyOf(request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow));
        var types = await _leaveRequestRepository.GetLeaveTypesAsync(employee.CompanyId, cancellationToken);
        var balances = await _leaveBalanceRepository.GetBalancesAsync(employee.Id, year, cancellationToken);
        return ApiResponse<IReadOnlyList<LeaveBalanceDto>>.Success(LeaveBalanceView.Build(employee.Uuid, year, types, balances, leaveYear: leaveYear));
    }
}
