using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Sets an employee's PAN, UAN and ESIC number. Blank values clear them.
/// </summary>
public record SetStatutoryIdsCommand(int EmployeeId, string? Pan, string? Uan, string? EsicNumber) : IRequest<ApiResponse<bool>>
{
    /// <summary>Trims and upper-cases a value; blank becomes null.</summary>
    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : Regex.Replace(value, "\\s+", string.Empty).ToUpperInvariant();
}
