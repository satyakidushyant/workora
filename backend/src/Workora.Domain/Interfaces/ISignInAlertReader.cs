namespace Workora.Domain.Interfaces;

/// <summary>Who hears that an account was locked, and the company whose email settings apply.</summary>
/// <param name="CompanyId">The person's own company (through their employee record), else the organization's first company.</param>
/// <param name="WatcherUserIds">Active users of the organization whose roles grant the permission, the locked person left out.</param>
public sealed record SignInAlertTarget(int? CompanyId, IReadOnlyList<int> WatcherUserIds);

/// <summary>Reads who to alert about a locked account. Runs during sign-in, before any organization is chosen, so it names the organization itself.</summary>
public interface ISignInAlertReader
{
    /// <summary>The watchers and company for a locked user of <paramref name="tenantId"/>.</summary>
    Task<SignInAlertTarget> TargetAsync(int tenantId, int userId, int? employeeId, string permission, CancellationToken cancellationToken = default);
}
