using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>
/// A company's financial year (e.g. 1 Apr 2026 – 31 Mar 2027). One year per company is the current one; years are closed in order
/// once they have ended.
/// </summary>
public class FinancialYear : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Gets the company the year belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the name, e.g. FY 2026-27; unique within the company.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets the first day.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Gets the last day.</summary>
    public DateOnly EndDate { get; private set; }

    /// <summary>Gets whether this is the company's current year.</summary>
    public bool IsCurrent { get; private set; }

    /// <summary>Gets whether the year is closed.</summary>
    public bool IsClosed { get; private set; }

    private FinancialYear() { }

    /// <summary>Creates an open financial year.</summary>
    public static FinancialYear Create(int companyId, string name, DateOnly startDate, DateOnly endDate, bool isCurrent = false) => new()
    {
        CompanyId = companyId,
        Name = name,
        StartDate = startDate,
        EndDate = endDate,
        IsCurrent = isCurrent,
        IsActive = true,
    };

    /// <summary>Changes the name and dates.</summary>
    public void Update(string name, DateOnly startDate, DateOnly endDate)
    {
        Name = name;
        StartDate = startDate;
        EndDate = endDate;
    }

    /// <summary>Makes this the current year.</summary>
    public void SetAsCurrent() => IsCurrent = true;

    /// <summary>Makes this no longer the current year.</summary>
    public void UnsetCurrent() => IsCurrent = false;

    /// <summary>Closes the year; a closed year is never current.</summary>
    public void Close()
    {
        IsClosed = true;
        IsCurrent = false;
    }

    /// <summary>Reopens a closed year.</summary>
    public void Reopen() => IsClosed = false;
}
