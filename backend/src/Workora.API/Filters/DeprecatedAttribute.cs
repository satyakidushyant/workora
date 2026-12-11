using System.Globalization;
using Workora.Shared.Constants.Messages;

namespace Workora.API.Filters;

/// <summary>
/// Marks an endpoint as being retired (NFR-SEC.9). Until <see cref="Sunset"/> every response carries
/// <c>Deprecation</c> (RFC 9745), <c>Sunset</c> (RFC 8594) and, when there is one, a <c>Link</c> to the successor, and each
/// call is logged as a warning. From the sunset date the endpoint answers 410 Gone with <c>ENDPOINT_RETIRED</c>.
/// <see cref="Middleware.DeprecationMiddleware"/> applies it, before authentication, so every caller sees it.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class DeprecatedAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="DeprecatedAttribute"/> class.</summary>
    /// <param name="since">The date the endpoint was deprecated, <c>yyyy-MM-dd</c>.</param>
    /// <param name="sunset">The date it stops working, <c>yyyy-MM-dd</c> (UTC midnight).</param>
    /// <param name="successor">The route that replaces it, e.g. <c>/api/v1/organizations/{uuid}</c>.</param>
    public DeprecatedAttribute(string since, string sunset, string? successor = null)
    {
        Since = DateOnly.ParseExact(since, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        Sunset = DateOnly.ParseExact(sunset, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Sunset <= Since)
        {
            throw new ArgumentException("The sunset date must be after the deprecation date.", nameof(sunset));
        }

        Successor = successor;
    }

    /// <summary>Gets the date the endpoint was deprecated.</summary>
    public DateOnly Since { get; }

    /// <summary>Gets the date the endpoint stops working.</summary>
    public DateOnly Sunset { get; }

    /// <summary>Gets the route that replaces it, if any.</summary>
    public string? Successor { get; }

    /// <summary>Gets the <c>Deprecation</c> header value: <c>@</c> and the Unix time of <see cref="Since"/>.</summary>
    public string DeprecationHeader => "@" + ToUtc(Since).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

    /// <summary>Gets the <c>Sunset</c> header value as an HTTP date.</summary>
    public string SunsetHeader => ToUtc(Sunset).ToString("r", CultureInfo.InvariantCulture);

    /// <summary>Gets the <c>Link</c> header value pointing at the successor, or null.</summary>
    public string? LinkHeader => Successor == null ? null : $"<{Successor}>; rel=\"successor-version\"";

    /// <summary>Whether the endpoint has been retired at <paramref name="now"/>.</summary>
    public bool IsRetired(DateTimeOffset now) => now >= ToUtc(Sunset);

    /// <summary>The message a caller gets once the endpoint is retired.</summary>
    public string RetiredMessage => Successor == null
        ? string.Format(CultureInfo.InvariantCulture, CommonMessages.EndpointRetiredFormat, Sunset.ToString("d MMM yyyy", CultureInfo.InvariantCulture))
        : string.Format(CultureInfo.InvariantCulture, CommonMessages.EndpointRetiredUseFormat, Sunset.ToString("d MMM yyyy", CultureInfo.InvariantCulture), Successor);

    private static DateTimeOffset ToUtc(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
