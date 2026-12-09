using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Logging;

namespace Workora.Infrastructure.Push;

/// <summary>Posts encrypted messages to the browsers' push services, signed with the installation's VAPID key (FR-37.2).</summary>
public sealed class WebPushSender : IPushSender
{
    private readonly PushSettings _settings;
    private readonly HttpClient _client;
    private readonly ILogger<WebPushSender> _logger;

    public WebPushSender(PushSettings settings, ILogger<WebPushSender> logger)
    {
        _settings = settings;
        _logger = logger;
        IsConfigured = WebPushCrypto.ValidKeys(settings.PublicKey, settings.PrivateKey);
        PublicKey = IsConfigured ? settings.PublicKey!.Trim() : null;
        _client = new HttpClient { Timeout = TimeSpan.FromSeconds(Math.Max(1, settings.TimeoutSeconds)) };
    }

    public bool IsConfigured { get; }

    public string? PublicKey { get; }

    public bool AcceptsEndpoint(string? endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint) || endpoint.Length > PushLimits.EndpointMaxLength
            || !Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var uri) || !string.IsNullOrEmpty(uri.UserInfo)) return false;
        if (uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && AllowedHost(uri.IdnHost)) return true;
        return _settings.AllowLoopback && uri.IsLoopback && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    public async Task<PushOutcome> SendAsync(PushTarget target, string payload, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured) return new PushOutcome(false, false, "Push is not set up.");
        if (!AcceptsEndpoint(target.Endpoint)) return new PushOutcome(false, true, "The push address is not allowed.");
        try
        {
            var uri = new Uri(target.Endpoint);
            var body = WebPushCrypto.Encrypt(Encoding.UTF8.GetBytes(payload), WebPushCrypto.FromBase64Url(target.P256dh), WebPushCrypto.FromBase64Url(target.Auth));
            using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new ByteArrayContent(body) };
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            request.Content.Headers.ContentEncoding.Add("aes128gcm");
            request.Headers.TryAddWithoutValidation("TTL", PushLimits.TimeToLiveSeconds.ToString());
            request.Headers.TryAddWithoutValidation("Urgency", "normal");
            request.Headers.TryAddWithoutValidation("Authorization", WebPushCrypto.VapidAuthorization(uri.GetLeftPart(UriPartial.Authority), _settings.Subject,
                PublicKey!, _settings.PrivateKey!.Trim(), DateTimeOffset.UtcNow.AddHours(PushLimits.VapidTokenHours)));

            using var response = await _client.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode) return new PushOutcome(true, false, null);
            var gone = response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone;
            var error = $"{(int)response.StatusCode} {response.ReasonPhrase}";
            if (!gone) _logger.LogWarning(PushLogMessages.SendFailed, target.Id, uri.Host, error);
            return new PushOutcome(false, gone, error);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or FormatException or System.Security.Cryptography.CryptographicException
                                      or ArgumentException)
        {
            if (cancellationToken.IsCancellationRequested) throw;
            _logger.LogWarning(PushLogMessages.SendFailed, target.Id, SafeHost(target.Endpoint), e.Message);
            // Keys a browser could never have made cannot be fixed by trying again.
            return new PushOutcome(false, e is FormatException or System.Security.Cryptography.CryptographicException or ArgumentException, e.Message);
        }
    }

    private bool AllowedHost(string host) => _settings.AllowedHosts.Any(h =>
        h.StartsWith("*.", StringComparison.Ordinal)
            ? host.EndsWith(h[1..], StringComparison.OrdinalIgnoreCase) && host.Length > h.Length - 1
            : string.Equals(host, h, StringComparison.OrdinalIgnoreCase));

    private static string SafeHost(string endpoint) => Uri.TryCreate(endpoint, UriKind.Absolute, out var u) ? u.Host : "?";
}
