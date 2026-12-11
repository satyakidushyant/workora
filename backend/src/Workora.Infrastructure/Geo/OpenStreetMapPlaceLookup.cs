using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Workora.Application.Common.Interfaces;

namespace Workora.Infrastructure.Geo;

/// <summary>Settings for the street-address lookup (section PlaceLookup).</summary>
public sealed class PlaceLookupSettings
{
    /// <summary>Whether addresses are looked up at all; off, the check-in screen shows coordinates only.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The reverse-geocoding address of an OpenStreetMap Nominatim service.</summary>
    public string Url { get; set; } = "https://nominatim.openstreetmap.org/reverse";
}

/// <summary>
/// Street addresses from OpenStreetMap's Nominatim. Only the position is sent, under a generic app name and never with a person's
/// details; at most one request a second, as the public service asks, and positions within about 11 m share a remembered answer.
/// </summary>
public sealed class OpenStreetMapPlaceLookup : IPlaceLookup, IDisposable
{
    private const int MaxRemembered = 5000;
    private static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(1100);
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(4);

    private readonly PlaceLookupSettings _settings;
    private readonly HttpClient _client;
    private readonly ConcurrentDictionary<string, string?> _remembered = new();
    private readonly SemaphoreSlim _turn = new(1, 1);
    private DateTimeOffset _last = DateTimeOffset.MinValue;

    public OpenStreetMapPlaceLookup(PlaceLookupSettings settings)
    {
        _settings = settings;
        _client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("Workora-HR/1.0");
        _client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
    }

    public async Task<string?> AddressAsync(decimal latitude, decimal longitude, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled || !Uri.TryCreate(_settings.Url, UriKind.Absolute, out var url)) return null;
        var key = string.Create(CultureInfo.InvariantCulture, $"{Math.Round(latitude, 4)},{Math.Round(longitude, 4)}");
        if (_remembered.TryGetValue(key, out var known)) return known;

        if (!await _turn.WaitAsync(MaxWait, cancellationToken)) return null;
        try
        {
            if (_remembered.TryGetValue(key, out known)) return known;
            var wait = _last + Gap - DateTimeOffset.UtcNow;
            if (wait > TimeSpan.Zero) await Task.Delay(wait, cancellationToken);
            _last = DateTimeOffset.UtcNow;

            var query = string.Create(CultureInfo.InvariantCulture, $"?format=jsonv2&zoom=18&addressdetails=0&lat={latitude}&lon={longitude}");
            var answer = await _client.GetFromJsonAsync<NominatimAnswer>(new Uri(url, query), cancellationToken);
            var address = string.IsNullOrWhiteSpace(answer?.DisplayName) ? null : answer!.DisplayName!.Trim();
            if (_remembered.Count >= MaxRemembered) _remembered.Clear();
            _remembered[key] = address;
            return address;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
        finally
        {
            _turn.Release();
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _turn.Dispose();
    }

    private sealed class NominatimAnswer
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}
