using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="GetMyLeaveBalancesQuery"/>.
/// </summary>
public class GetMyLeaveBalancesQueryHandler : IRequestHandler<GetMyLeaveBalancesQuery, ApiResponse<IReadOnlyList<LeaveBalanceDto>>>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILeaveBalanceRepository _leaveBalanceRepository;
    private readonly ILeaveYears _leaveYears;
    private readonly ILeaveRequestRepository _leaveRequestRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyLeaveBalancesQueryHandler"/> class.
    /// </summary>
    public GetMyLeaveBalancesQueryHandler(
        ICurrentUserService currentUserService,
        IUserRepository userRepository,
        IEmployeeRepository employeeRepository,
        ILeaveBalanceRepository leaveBalanceRepository, ILeaveYears leaveYears,
        ILeaveRequestRepository leaveRequestRepository)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
        _leaveBalanceRepository = leaveBalanceRepository;
        _leaveYears = leaveYears;
        _leaveRequestRepository = leaveRequestRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<LeaveBalanceDto>>> Handle(GetMyLeaveBalancesQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<LeaveBalanceDto>>.Success([], LeaveMessages.YourUserAccountIsNotLinked);
        }

        var leaveYear = await _leaveYears.ForCompanyAsync(employee.CompanyId, cancellationToken);
        var year = request.Year > 0 ? request.Year : leaveYear.KeyOf(request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow));
        var types = await _leaveRequestRepository.GetLeaveTypesAsync(employee.CompanyId, cancellationToken);
        var balances = await _leaveBalanceRepository.GetBalancesAsync(employee.Id, year, cancellationToken);
        return ApiResponse<IReadOnlyList<LeaveBalanceDto>>.Success(
            LeaveBalanceView.Build(employee.Uuid, year, types, balances, leaveYear: leaveYear),
            LeaveMessages.BalancesRetrieved);
    }
}
