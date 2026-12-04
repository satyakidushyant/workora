using Workora.Domain.Enums;

namespace Workora.Application.Features.Onboarding.DTOs;

/// <summary>An employee's onboarding with its progress.</summary>
public record OnboardingDto(int Id, int EmployeeId, string EmployeeName, string EmployeeCode, string? DepartmentName, string? DesignationTitle,
    DateOnly StartDate, OnboardingStatus Status, DateTimeOffset? CompletedAt, string? CancelReason,
    int Total, int Done, int ToCheck, int Overdue, DateOnly? NextDueDate)
{
    /// <summary>Maps an onboarding (employee, department, designation and items loaded).</summary>
    public static OnboardingDto From(Domain.Entities.Onboarding o, DateOnly today)
    {
        var e = o.Employee;
        return new OnboardingDto(o.Id, o.EmployeeId, $"{e.FirstName} {e.LastName}".Trim(), e.EmployeeCode, e.Department?.Name, e.Designation?.Title,
            o.StartDate, o.Status, o.CompletedAt, o.CancelReason,
            o.Items.Count, o.ClosedCount, o.ToCheckCount, o.IsOpen ? o.OverdueCount(today) : 0, o.IsOpen ? o.NextDueDate : null);
    }
}
