using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A report made in the report builder and kept under a name: its data set and its definition (columns, filters,
/// grouping and sort, as JSON). Its owner may share it with everyone in the company who can open reports.
/// </summary>
public class SavedReport : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>The longest name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>The longest data set key.</summary>
    public const int DatasetMaxLength = 30;

    /// <summary>The company it belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The user who saved it.</summary>
    public int OwnerUserId { get; private set; }

    /// <summary>Its name, unique for its owner in the company.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>The data set it reads, e.g. <c>employees</c>.</summary>
    public string Dataset { get; private set; } = null!;

    /// <summary>The definition as JSON.</summary>
    public string Definition { get; private set; } = null!;

    /// <summary>Whether others in the company who can open reports see it.</summary>
    public bool IsShared { get; private set; }

    private SavedReport() { }

    /// <summary>Saves a new report.</summary>
    public static SavedReport Create(int companyId, int ownerUserId, string name, string dataset, string definition, bool isShared) => new()
    {
        CompanyId = companyId,
        OwnerUserId = ownerUserId,
        Name = name.Trim(),
        Dataset = dataset,
        Definition = definition,
        IsShared = isShared
    };

    /// <summary>Replaces its name, definition and sharing.</summary>
    public void Change(string name, string dataset, string definition, bool isShared)
    {
        Name = name.Trim();
        Dataset = dataset;
        Definition = definition;
        IsShared = isShared;
    }
}
