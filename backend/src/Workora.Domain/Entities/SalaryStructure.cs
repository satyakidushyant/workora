using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// Defines a compensation salary package template.
/// </summary>
public class SalaryStructure : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>
    /// Foreign key identifier for the parent company.
    /// </summary>
    public int CompanyId { get; private set; }

    /// <summary>Row version (PostgreSQL <c>xmin</c>); a save against an older version is refused (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>
    /// Descriptive name of the salary package (e.g., "Executive Level 1", "Engineering Standard").
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Brief description of the salary package.
    /// </summary>
    public string? Description { get; private set; }

    private readonly List<SalaryComponent> _components = new();
    /// <summary>
    /// Collection of earning and deduction breakdown components.
    /// </summary>
    public IReadOnlyCollection<SalaryComponent> Components => _components.AsReadOnly();

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private SalaryStructure() { }

    /// <summary>
    /// Creates a new SalaryStructure instance.
    /// </summary>
    public static SalaryStructure Create(
        int companyId,
        string name,
        string? description = null)
    {
        return new SalaryStructure
        {
            CompanyId = companyId,
            Name = name,
            Description = description,
            IsActive = true
        };
    }

    /// <summary>
    /// Updates salary structure details.
    /// </summary>
    public void Update(string name, string? description)
    {
        Name = name;
        Description = description;
    }

    /// <summary>
    /// Adds a component breakdown item to the structure.
    /// </summary>
    public void AddComponent(SalaryComponent component)
    {
        _components.Add(component);
    }

    /// <summary>
    /// Clears and replaces all components.
    /// </summary>
    public void SetComponents(IEnumerable<SalaryComponent> components)
    {
        _components.Clear();
        _components.AddRange(components);
    }
}
