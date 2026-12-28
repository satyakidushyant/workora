using Workora.Domain.Entities;

namespace Workora.Application.Features.Push.DTOs;

/// <summary>Whether push can be used and the key browsers subscribe with.</summary>
public sealed record PushConfigDto(bool Available, bool CompanyEnabled, string? PublicKey);

/// <summary>A device the person gets push notifications on.</summary>
public sealed record PushDeviceDto(Guid Id, string? Label, string Endpoint, DateTimeOffset SubscribedAt)
{
    public static PushDeviceDto From(PushSubscription s) => new(s.Uuid, s.Label, s.Endpoint, s.SubscribedAt);
}
