namespace Workora.Domain.Interfaces;

/// <summary>An active employee's birthday and joining date, for the dashboard's birthdays and work anniversaries.</summary>
/// <param name="Uuid">The employee's uuid.</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="Designation">The designation title.</param>
/// <param name="DateOfBirth">Date of birth (only the day and month leave the server).</param>
/// <param name="HireDate">Joining date.</param>
public sealed record PeopleDatesRow(Guid Uuid, string FirstName, string LastName, string? Designation, DateOnly DateOfBirth, DateOnly HireDate);
