using Workora.Domain.Common;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A gate screen that shows a QR code changing every 30 seconds; employees scan it with their phone to check in or out (FR-17.6).
/// The screen opens a display link with its own key, of which only the lookup part and a hash are stored. The codes are signed with
/// a key derived from the point's uuid and <see cref="KeyVersion"/>, so a new link also ends every code of the old one.
/// </summary>
public class QrPoint : TenantAuditableEntity, ICompanyScoped
{
    private QrPoint() { }

    /// <summary>The company whose employees scan the point.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The branch the screen stands in; when set, only that branch's employees can use it.</summary>
    public int? BranchId { get; private set; }

    /// <summary>The branch the screen stands in.</summary>
    public Branch? Branch { get; private set; }

    /// <summary>A name HR recognises, such as "Main gate".</summary>
    public string Name { get; private set; } = null!;

    /// <summary>The lookup part of the display key (shown to HR to tell links apart).</summary>
    public string KeyPrefix { get; private set; } = null!;

    /// <summary>SHA-256 of the whole display key, hex.</summary>
    public string KeyHash { get; private set; } = null!;

    /// <summary>When the current display link was made.</summary>
    public DateTimeOffset KeyIssuedAt { get; private set; }

    /// <summary>Which code-signing key the point uses; raised with every new link so old codes stop working.</summary>
    public int KeyVersion { get; private set; }

    /// <summary>Adds a point with its first display key.</summary>
    /// <param name="companyId">The owning company.</param>
    /// <param name="branchId">The branch, if the point is for one branch only.</param>
    /// <param name="name">The point name.</param>
    /// <param name="keyPrefix">The display key's lookup part.</param>
    /// <param name="keyHash">The display key's hash.</param>
    /// <param name="now">The time now.</param>
    /// <returns>The new point.</returns>
    public static QrPoint Create(int companyId, int? branchId, string name, string keyPrefix, string keyHash, DateTimeOffset now)
    {
        var point = new QrPoint { CompanyId = companyId, IsActive = true, KeyVersion = 1 };
        point.Update(branchId, name);
        point.SetKey(keyPrefix, keyHash, now);
        return point;
    }

    /// <summary>Changes the name and branch.</summary>
    /// <param name="branchId">The branch, or null for every branch of the company.</param>
    /// <param name="name">The point name.</param>
    public void Update(int? branchId, string name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length is < QrPointLimits.NameMinLength or > QrPointLimits.NameMaxLength)
        {
            throw new DomainException(string.Format(QrPointMessages.NameLengthFormat, QrPointLimits.NameMinLength, QrPointLimits.NameMaxLength));
        }

        BranchId = branchId;
        Name = trimmed;
    }

    /// <summary>Replaces the display key and moves to a new code-signing key; the old link and its codes stop working.</summary>
    /// <param name="keyPrefix">The new key's lookup part.</param>
    /// <param name="keyHash">The new key's hash.</param>
    /// <param name="now">The time now.</param>
    public void RenewLink(string keyPrefix, string keyHash, DateTimeOffset now)
    {
        SetKey(keyPrefix, keyHash, now);
        KeyVersion++;
    }

    /// <summary>Turns the point on or off; an off point shows no code and its codes are refused.</summary>
    /// <param name="active">Whether the point is on.</param>
    public void SetActive(bool active) => IsActive = active;

    private void SetKey(string keyPrefix, string keyHash, DateTimeOffset now)
    {
        KeyPrefix = keyPrefix;
        KeyHash = keyHash;
        KeyIssuedAt = now;
    }
}
