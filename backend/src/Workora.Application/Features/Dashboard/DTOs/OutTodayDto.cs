using System.Text.Json;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>A colleague out of the office today.</summary>
/// <param name="EmployeeUuid">The employee.</param>
/// <param name="Name">Full name.</param>
/// <param name="Designation">Designation title.</param>
/// <param name="Reason">"leave" or "field".</param>
/// <param name="Detail">The leave type, or the field visit's purpose and client.</param>
public sealed record OutTodayDto(Guid EmployeeUuid, string Name, string? Designation, string Reason, string? Detail)
{
    /// <summary>Maps a row.</summary>
    /// <param name="r">The row.</param>
    /// <returns>The DTO.</returns>
    public static OutTodayDto From(OutTodayRow r) =>
        new(r.Uuid, $"{r.FirstName} {r.LastName}".Trim(), r.Designation, JsonNamingPolicy.CamelCase.ConvertName(r.Reason.ToString()),
            r.Reason == OutOfOfficeReason.Leave ? r.LeaveTypeName : FieldDetail(r.VisitPurpose, r.ClientName));

    private static string? FieldDetail(string? purpose, string? client) =>
        (string.IsNullOrWhiteSpace(purpose), string.IsNullOrWhiteSpace(client)) switch
        {
            (false, false) => string.Format(DashboardMessages.FieldVisitDetailFormat, purpose, client),
            (false, true) => purpose,
            (true, false) => client,
            _ => null
        };
}
