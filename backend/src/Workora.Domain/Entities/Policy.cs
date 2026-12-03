using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Represents an organizational policy, handbook, or standard operating procedure.
/// </summary>
public class Policy : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// Foreign key identifier for the parent company.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>
    /// Title of the policy document.
    /// </summary>
    public string Title { get; private set; } = null!;

    /// <summary>
    /// Full policy markdown or formatted content.
    /// </summary>
    public string Content { get; private set; } = null!;

    /// <summary>
    /// Policy version (e.g. "1.0", "2.1").
    /// </summary>
    public string Version { get; private set; } = "1.0";

    /// <summary>
    /// Effective starting date.
    /// </summary>
    public DateOnly EffectiveDate { get; private set; }

    /// <summary>
    /// Indicates whether employees must acknowledge having read this policy.
    /// </summary>
    public bool RequiresAcknowledgment { get; private set; }

    private readonly List<PolicyAcknowledgment> _acknowledgments = new();
    /// <summary>
    /// Collection of employee acknowledgments.
    /// </summary>
    public IReadOnlyCollection<PolicyAcknowledgment> Acknowledgments => _acknowledgments.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private Policy() { }

    /// <summary>
    /// Creates a new Policy instance.
    /// </summary>
    public static Policy Create(
        int companyId,
        string title,
        string content,
        string version,
        DateOnly effectiveDate,
        bool requiresAcknowledgment = true)
    {
        return new Policy
        {
            CompanyId = companyId,
            Title = title,
            Content = content,
            Version = version,
            EffectiveDate = effectiveDate,
            RequiresAcknowledgment = requiresAcknowledgment,
            IsActive = true
        };
    }
}
