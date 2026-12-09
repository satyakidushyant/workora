using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Logging;

namespace Workora.Infrastructure.Sms;

/// <summary>Picks the transport from <see cref="SmsDeliverySettings"/>; Log when the chosen one is not set up.</summary>
public static class SmsTransportFactory
{
    public static ISmsTransport Create(SmsDeliverySettings settings, ILoggerFactory loggers)
    {
        if (string.Equals(settings.Delivery, "Http", StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(settings.Http.Url, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttps || url.IsLoopback))
            return new HttpSmsTransport(settings.Http, url);
        if (string.Equals(settings.Delivery, "Folder", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(settings.FolderDirectory))
            return new FolderSmsTransport(settings.FolderDirectory);
        return new LogSmsTransport(loggers.CreateLogger<LogSmsTransport>());
    }
}

/// <summary>Posts each text to a text message service as JSON.</summary>
public sealed class HttpSmsTransport : ISmsTransport
{
    private readonly HttpClient _client;
    private readonly string? _from;

    public HttpSmsTransport(SmsHttpSettings settings, Uri url)
    {
        _from = string.IsNullOrWhiteSpace(settings.From) ? null : settings.From.Trim();
        _client = new HttpClient { BaseAddress = url, Timeout = TimeSpan.FromSeconds(Math.Max(1, settings.TimeoutSeconds)) };
        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey.Trim());
    }

    public string Mode => "Http";

    public async Task SendAsync(SmsEnvelope sms, CancellationToken cancellationToken = default)
    {
        using var response = await _client.PostAsJsonAsync(string.Empty, new { to = sms.To, from = _from, text = sms.Body, reference = sms.Reference },
            cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"The text message service answered {(int)response.StatusCode} {response.ReasonPhrase}.");
    }
}

/// <summary>Writes each text to a file in a folder, for testing without a text message service.</summary>
public sealed class FolderSmsTransport : ISmsTransport
{
    private readonly string _directory;

    public FolderSmsTransport(string directory) => _directory = directory;

    public string Mode => "Folder";

    public async Task SendAsync(SmsEnvelope sms, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{sms.Reference}.txt");
        await File.WriteAllTextAsync(path, $"To: {sms.To}\nKind: {sms.Kind}\n\n{sms.Body}\n", new UTF8Encoding(false), cancellationToken);
    }
}

/// <summary>Only writes who a text was for to the log; nothing is delivered.</summary>
public sealed class LogSmsTransport : ISmsTransport
{
    private readonly ILogger<LogSmsTransport> _logger;

    public LogSmsTransport(ILogger<LogSmsTransport> logger) => _logger = logger;

    public string Mode => "Log";

    public Task SendAsync(SmsEnvelope sms, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(SmsLogMessages.Logged, sms.Kind, sms.To.Length <= 4 ? sms.To : new string('•', sms.To.Length - 4) + sms.To[^4..]);
        return Task.CompletedTask;
    }
}
