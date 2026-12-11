namespace Workora.Application.Common.Interfaces;

/// <summary>Turns a map position into a street address for the check-in screen.</summary>
public interface IPlaceLookup
{
    /// <summary>The address near the position, or null when it cannot be found right now.</summary>
    Task<string?> AddressAsync(decimal latitude, decimal longitude, CancellationToken cancellationToken = default);
}
