using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Broadcasts.DTOs;

/// <summary>An organization on a broadcast; one removed from Workora since has no id.</summary>
public sealed record BroadcastOrganizationDto(Guid? Id, string Name);

/// <summary>A sent broadcast.</summary>
public sealed record BroadcastDto(Guid Id, string Title, string Message, BroadcastKind Kind, bool AllOrganizations,
    IReadOnlyList<BroadcastOrganizationDto> Organizations, bool SendEmail, int RecipientCount, int EmailCount, DateTimeOffset SentAt,
    string SentByName)
{
    /// <summary>Maps a broadcast with the organizations it went to, by key.</summary>
    public static BroadcastDto From(PlatformBroadcast b, IReadOnlyDictionary<int, BroadcastOrganizationDto> organizations) =>
        new(b.Uuid, b.Title, b.Message, b.Kind, b.AllOrganizations,
            b.TenantIds.Select(id => organizations.TryGetValue(id, out var o) ? o : new BroadcastOrganizationDto(null, BroadcastMessages.RemovedOrganization)).ToList(),
            b.SendEmail, b.RecipientCount, b.EmailCount, b.SentAt, b.SentByName);
}

/// <summary>Whom a broadcast would reach: organizations with at least one admin, admins, admins with an email.</summary>
public sealed record BroadcastAudienceDto(int Organizations, int Admins, int WithEmail, int WithoutAdmins);

