using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// A company's own wording for one kind of email (FR-37.4): a subject and a plain-text body with <c>{{placeholders}}</c>. Without one,
/// Workora's wording is used.
/// </summary>
public class EmailTemplate : TenantEntity, ICompanyScoped
{
    /// <summary>Gets the company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the kind of email.</summary>
    public EmailKind Kind { get; private set; }

    /// <summary>Gets the subject.</summary>
    public string Subject { get; private set; } = null!;

    /// <summary>Gets the plain-text body.</summary>
    public string Body { get; private set; } = null!;

    /// <summary>Gets when it was last changed.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    private EmailTemplate() { }

    /// <summary>A company's wording for a kind of email.</summary>
    public static EmailTemplate Create(int companyId, EmailKind kind, string subject, string body, DateTimeOffset at) => new()
    {
        CompanyId = companyId,
        Kind = kind,
        Subject = subject.Trim(),
        Body = body.Trim(),
        UpdatedAt = at,
        IsActive = true
    };

    /// <summary>Changes the wording.</summary>
    public void Change(string subject, string body, DateTimeOffset at)
    {
        Subject = subject.Trim();
        Body = body.Trim();
        UpdatedAt = at;
    }
}
