using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Broadcasts.DTOs;

/// <summary>An organization on a broadcast.</summary>
public sealed record BroadcastOrganizationDto(int Id, string Name);

/// <summary>A sent broadcast.</summary>
public sealed record BroadcastDto(int Id, string Title, string Message, BroadcastKind Kind, bool AllOrganizations,
    IReadOnlyList<BroadcastOrganizationDto> Organizations, bool SendEmail, int RecipientCount, int EmailCount, DateTimeOffset SentAt,
    string SentByName)
{
    /// <summary>Maps a broadcast with the organization names it went to.</summary>
    public static BroadcastDto From(PlatformBroadcast b, IReadOnlyDictionary<int, string> names) =>
        new(b.Id, b.Title, b.Message, b.Kind, b.AllOrganizations,
            b.TenantIds.Select(id => new BroadcastOrganizationDto(id, names.TryGetValue(id, out var n) ? n : $"#{id}")).ToList(),
            b.SendEmail, b.RecipientCount, b.EmailCount, b.SentAt, b.SentByName);
}

/// <summary>Whom a broadcast would reach: organizations with at least one admin, admins, admins with an email.</summary>
public sealed record BroadcastAudienceDto(int Organizations, int Admins, int WithEmail, int WithoutAdmins);

