using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// Credits a company's monthly leave and carries unused days into the new year (FR-21.2). Safe to run any number of
/// times: a balance is credited only for months not yet credited and receives its carry forward once.
/// </summary>
public interface ILeaveAccrualProcessor
{
    /// <summary>
    /// Runs accrual and carry forward for one company of the current tenant as of <paramref name="today"/>.
    /// </summary>
    Task<LeaveAccrualResultDto> RunAsync(int companyId, DateOnly today, CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class LeaveAccrualProcessor : ILeaveAccrualProcessor
{
    private readonly ILeaveRequestRepository _leaveRequests;
    private readonly ILeaveBalanceRepository _balances;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILeaveYears _leaveYears;

    /// <summary>
    /// Initializes a new instance of the <see cref="LeaveAccrualProcessor"/> class.
    /// </summary>
    public LeaveAccrualProcessor(ILeaveRequestRepository leaveRequests, ILeaveBalanceRepository balances, IUnitOfWork unitOfWork, ILeaveYears leaveYears)
    {
        _leaveYears = leaveYears;
        _leaveRequests = leaveRequests;
        _balances = balances;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<LeaveAccrualResultDto> RunAsync(int companyId, DateOnly today, CancellationToken cancellationToken)
    {
        var leaveYear = await _leaveYears.ForCompanyAsync(companyId, cancellationToken);
        var year = leaveYear.KeyOf(today);
        var types = (await _leaveRequests.GetLeaveTypesAsync(companyId, cancellationToken))
            .Where(t => t.IsActive && t.CompanyId == companyId && (t.AccrualMethod == LeaveAccrualMethod.Monthly || t.CarryForwardLimit > 0))
            .ToList();
        if (types.Count == 0)
        {
            return new LeaveAccrualResultDto(year, 0, 0, 0, 0);
        }

        var employees = await _balances.GetEmployeesOnBooksAsync(companyId, today, cancellationToken);
        var current = (await _balances.GetCompanyBalancesAsync(companyId, year, cancellationToken))
            .ToDictionary(b => (b.EmployeeId, b.LeaveTypeId));
        var previous = types.Any(t => t.CarryForwardLimit > 0)
            ? (await _balances.GetCompanyBalancesAsync(companyId, year - 1, cancellationToken)).ToDictionary(b => (b.EmployeeId, b.LeaveTypeId))
            : new();
        var yearStart = leaveYear.Start(year);

        int credited = 0, carried = 0;
        decimal creditedDays = 0, carriedDays = 0;
        foreach (var employee in employees)
        {
            foreach (var type in types)
            {
                current.TryGetValue((employee.Id, type.Id), out var balance);
                if (type.CarryForwardLimit > 0 && employee.HireDate < yearStart && balance?.CarriedForwardDays == null)
                {
                    previous.TryGetValue((employee.Id, type.Id), out var last);
                    var days = LeaveAccrual.CarryForward(type, last);
                    if (balance == null)
                    {
                        balance = LeaveAccrual.NewBalance(employee.Id, type, year, today, leaveYear);
                        await _balances.AddAsync(balance, cancellationToken);
                        current[(employee.Id, type.Id)] = balance;
                    }

                    balance.CarryForward(days);
                    if (days > 0)
                    {
                        carried++;
                        carriedDays += days;
                    }
                }

                if (balance != null)
                {
                    var added = LeaveAccrual.TopUp(balance, type, today, leaveYear);
                    if (added > 0)
                    {
                        credited++;
                        creditedDays += added;
                    }
                }
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new LeaveAccrualResultDto(year, credited, creditedDays, carried, carriedDays);
    }
}
