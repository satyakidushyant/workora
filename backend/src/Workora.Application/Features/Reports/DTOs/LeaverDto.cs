namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Someone who left in the year.</summary>
/// <param name="Voluntary">They resigned; otherwise their employment was ended.</param>
/// <param name="Reason">Why they left, when recorded; not shown in support mode without sensitive-data access.</param>
public sealed record LeaverDto(
    Guid EmployeeId,
    string Name,
    string EmployeeCode,
    string Department,
    DateOnly HireDate,
    DateOnly ExitDate,
    bool Voluntary,
    string? Reason,
    int TenureMonths);
