using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Leave.Common;

/// <summary>
/// Builds the balance list shown for an employee and year.
/// </summary>
public static class LeaveBalanceView
{
    /// <summary>
    /// Returns one row per leave type. Active types without a stored balance show the annual quota;
    /// inactive types only appear when a balance exists. Rows not yet stored have id 0.
    /// </summary>
    public static IReadOnlyList<LeaveBalanceDto> Build(
        int employeeId,
        int year,
        IEnumerable<LeaveType> leaveTypes,
        IEnumerable<LeaveBalance> balances,
        DateOnly? today = null)
    {
        var asOf = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var byType = balances.ToDictionary(b => b.LeaveTypeId);
        var rows = new List<LeaveBalanceDto>();
        foreach (var type in leaveTypes.OrderBy(t => t.Name))
        {
            if (byType.TryGetValue(type.Id, out var balance))
            {
                rows.Add(new LeaveBalanceDto(balance.Id, employeeId, type.Id, type.Name, type.Code, year,
                    balance.AllocatedDays, balance.UsedDays, balance.PendingDays, balance.AvailableDays)
                {
                    CarriedForwardDays = balance.CarriedForwardDays ?? 0,
                    EncashedDays = balance.EncashedDays,
                });
            }
            else if (type.IsActive)
            {
                var opening = LeaveAccrual.Opening(type, year, asOf);
                rows.Add(new LeaveBalanceDto(0, employeeId, type.Id, type.Name, type.Code, year,
                    opening, 0, 0, opening));
            }
        }

        return rows;
    }
}
