namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>A colleague's coming work anniversary.</summary>
/// <param name="EmployeeUuid">The employee.</param>
/// <param name="Name">Full name.</param>
/// <param name="Designation">Designation title.</param>
/// <param name="PhotoUrl">Profile photo; null, as employees have no photo yet.</param>
/// <param name="Date">The next anniversary of the joining date.</param>
/// <param name="Years">Completed years on that date (1 or more).</param>
/// <param name="DaysAway">Days from today; 0 is today.</param>
/// <param name="IsToday">Whether it is today.</param>
public sealed record AnniversaryDto(Guid EmployeeUuid, string Name, string? Designation, string? PhotoUrl, DateOnly Date, int Years, int DaysAway,
    bool IsToday);
