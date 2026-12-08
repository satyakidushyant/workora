using Workora.Domain.Common;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Domain;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents a user account in the system.
/// </summary>
public class User : TenantOptionalAuditableEntity
{
    /// <summary>
    /// The user's email address, used for login.
    /// </summary>
    public EmailAddress Email { get; private set; } = null!;

    /// <summary>
    /// The user's first name.
    /// </summary>
    public string FirstName { get; private set; } = null!;

    /// <summary>
    /// The user's last name.
    /// </summary>
    public string LastName { get; private set; } = null!;

    /// <summary>
    /// The hashed password.
    /// </summary>
    public string PasswordHash { get; private set; } = null!;

    /// <summary>
    /// Optional foreign key to an employee record.
    /// </summary>
    public int? EmployeeId { get; private set; }

    /// <summary>
    /// Count of consecutive failed login attempts.
    /// </summary>
    public int FailedLoginAttempts { get; private set; }

    /// <summary>
    /// The date and time when the account will be unlocked.
    /// </summary>
    public DateTimeOffset? LockoutEnd { get; private set; }

    /// <summary>
    /// Gets the security version (claim <c>sv</c>). Raising it ends every access token issued before:
    /// the next request fails with <c>SESSION_REVOKED</c> and the client must refresh or sign in again.
    /// </summary>
    public int SecurityVersion { get; private set; } = 1;

    private readonly List<UserRole> _userRoles = new();

    /// <summary>
    /// Gets the navigation collection of user role assignments.
    /// </summary>
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private User() { } // Required for EF Core

    /// <summary>
    /// Creates a new User instance.
    /// </summary>
    /// <param name="email">The user's email.</param>
    /// <param name="firstName">The user's first name.</param>
    /// <param name="lastName">The user's last name.</param>
    /// <param name="passwordHash">The hashed password.</param>
    /// <param name="employeeId">The optional employee ID.</param>
    /// <returns>A new User entity.</returns>
    public static User Create(EmailAddress email, string firstName, string lastName, string passwordHash, int? employeeId = null)
    {
        return new User
        {
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            PasswordHash = passwordHash,
            EmployeeId = employeeId,
            IsActive = true
        };
    }

    /// <summary>
    /// Updates the user's password hash.
    /// </summary>
    /// <param name="newPasswordHash">The new hashed password.</param>
    public void UpdatePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
        BumpSecurityVersion();
    }

    /// <summary>
    /// Ends the user's current access tokens (role, company access or password changed, account deactivated).
    /// </summary>
    public void BumpSecurityVersion()
    {
        SecurityVersion++;
    }

    /// <summary>
    /// Increments the failed login attempts and locks out the account if threshold is reached.
    /// </summary>
    public void RecordFailedLogin()
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= SignInLimits.MaxFailedAttempts)
        {
            LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(SignInLimits.LockoutMinutes);
        }
    }

    /// <summary>
    /// Resets the failed login attempts and removes lockout.
    /// </summary>
    public void ResetFailedLogin()
    {
        FailedLoginAttempts = 0;
        LockoutEnd = null;
    }

    /// <summary>
    /// Updates the user's profile details.
    /// </summary>
    /// <param name="firstName">The updated first name.</param>
    /// <param name="lastName">The updated last name.</param>
    /// <param name="employeeId">The optional linked employee ID.</param>
    public void UpdateProfile(string firstName, string lastName, int? employeeId = null)
    {
        FirstName = firstName;
        LastName = lastName;
        EmployeeId = employeeId;
    }

    /// <summary>
    /// Deactivates the user account.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
        BumpSecurityVersion();
    }

    /// <summary>
    /// Reactivates the user account.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Links an employee record to this user account.
    /// </summary>
    /// <param name="employeeId">The employee ID.</param>
    public void LinkEmployee(int employeeId)
    {
        EmployeeId = employeeId;
    }

    /// <summary>
    /// Checks if the user is currently locked out.
    /// </summary>
    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTimeOffset.UtcNow;
}

