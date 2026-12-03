using Workora.Application.Common.Interfaces;

namespace Workora.Infrastructure.Services;

/// <summary>
/// The real clock.
/// </summary>
public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
