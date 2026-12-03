namespace Workora.Application.Common.Interfaces;

/// <summary>
/// Builds links into the web app sent in emails. The base URL comes from configuration (<c>App:FrontendBaseUrl</c>).
/// </summary>
public interface IAppLinkBuilder
{
    /// <summary>Returns the set-password link of an invitation.</summary>
    /// <param name="rawToken">The raw (unhashed) token.</param>
    /// <param name="email">The user's email address.</param>
    /// <returns>An absolute URL.</returns>
    string SetPassword(string rawToken, string email);

    /// <summary>Returns the reset-password link.</summary>
    /// <param name="rawToken">The raw (unhashed) token.</param>
    /// <param name="email">The user's email address.</param>
    /// <returns>An absolute URL.</returns>
    string ResetPassword(string rawToken, string email);

    /// <summary>Returns the link to a candidate's offer letter.</summary>
    /// <param name="rawToken">The raw (unhashed) token.</param>
    /// <returns>An absolute URL.</returns>
    string OfferLetter(string rawToken);
}
