using Microsoft.Extensions.Configuration;
using Workora.Application.Common.Interfaces;

namespace Workora.Infrastructure.Services;

/// <summary>
/// Builds web-app links from <c>App:FrontendBaseUrl</c> (default <c>https://app.workora.com</c>).
/// </summary>
public sealed class AppLinkBuilder : IAppLinkBuilder
{
    /// <summary>Base URL used when none is configured.</summary>
    public const string DefaultBaseUrl = "https://app.workora.com";

    private readonly string _baseUrl;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppLinkBuilder"/> class.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    public AppLinkBuilder(IConfiguration configuration)
    {
        var configured = configuration["App:FrontendBaseUrl"];
        _baseUrl = (string.IsNullOrWhiteSpace(configured) ? DefaultBaseUrl : configured.Trim()).TrimEnd('/');
    }

    /// <inheritdoc />
    public string SetPassword(string rawToken, string email) => Build("auth/set-password", rawToken, email);

    /// <inheritdoc />
    public string ResetPassword(string rawToken, string email) => Build("auth/reset-password", rawToken, email);

    /// <inheritdoc />
    public string OfferLetter(string rawToken) => $"{_baseUrl}/offer?token={Uri.EscapeDataString(rawToken)}";

    /// <inheritdoc />
    public string App(string path) => _baseUrl + (path.StartsWith('/') ? path : "/" + path);

    private string Build(string path, string rawToken, string email) =>
        $"{_baseUrl}/{path}?token={Uri.EscapeDataString(rawToken)}&email={Uri.EscapeDataString(email)}";
}
