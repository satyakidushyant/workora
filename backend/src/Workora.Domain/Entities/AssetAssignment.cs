using Workora.Domain.Common;

namespace Workora.Domain.Entities;

/// <summary>One hand-over of an asset to an employee.</summary>
public class AssetAssignment : TenantEntity
{
    /// <summary>The asset.</summary>
    public int AssetId { get; private set; }

    /// <summary>The asset.</summary>
    public Asset Asset { get; private set; } = null!;

    /// <summary>Who has (or had) it.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Who has (or had) it.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Day it was handed over.</summary>
    public DateOnly AssignedDate { get; private set; }

    /// <summary>Day it came back; null while the employee still has it.</summary>
    public DateOnly? ReturnedDate { get; private set; }

    /// <summary>Note made when handing it over (accessories, condition...).</summary>
    public string? Notes { get; private set; }

    /// <summary>Condition noted when it came back.</summary>
    public string? ReturnCondition { get; private set; }

    /// <summary>User who handed it over.</summary>
    public int? AssignedByUserId { get; private set; }

    /// <summary>User who took it back.</summary>
    public int? ReturnedByUserId { get; private set; }

    private AssetAssignment() { }

    internal static AssetAssignment Create(int assetId, int employeeId, DateOnly assignedDate, string? notes, int? userId) => new()
    {
        AssetId = assetId,
        EmployeeId = employeeId,
        AssignedDate = assignedDate,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        AssignedByUserId = userId,
        IsActive = true
    };

    internal void MarkReturned(DateOnly returnedDate, string? condition, int? userId)
    {
        ReturnedDate = returnedDate;
        ReturnCondition = string.IsNullOrWhiteSpace(condition) ? null : condition.Trim();
        ReturnedByUserId = userId;
        IsActive = false;
    }
}
