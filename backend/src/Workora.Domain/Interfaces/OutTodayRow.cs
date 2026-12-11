using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>A colleague out of the office today: on approved leave or on a field visit.</summary>
/// <param name="EmployeeId">The employee's id.</param>
/// <param name="Uuid">The employee's uuid.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="Designation">The designation title.</param>
/// <param name="Reason">Leave or field.</param>
/// <param name="LeaveTypeName">The leave type, for leave.</param>
/// <param name="VisitPurpose">The visit purpose, for a field visit.</param>
/// <param name="ClientName">The client visited, for a field visit.</param>
public sealed record OutTodayRow(int EmployeeId, Guid Uuid, string FirstName, string LastName, string? Designation, OutOfOfficeReason Reason,
    string? LeaveTypeName, string? VisitPurpose, string? ClientName);
