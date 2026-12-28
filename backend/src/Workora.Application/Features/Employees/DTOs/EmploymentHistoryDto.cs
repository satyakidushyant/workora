namespace Workora.Application.Features.Employees.DTOs;

/// <summary>
/// Employment history transition DTO.
/// </summary>
public class EmploymentHistoryDto
{
    /// <summary>Identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>Effective transition date.</summary>
    public DateOnly EffectiveDate { get; set; }

    /// <summary>Event type description.</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>Previous department uuid.</summary>
    public Guid? PreviousDepartmentId { get; set; }

    /// <summary>New department uuid.</summary>
    public Guid? NewDepartmentId { get; set; }

    /// <summary>Previous designation uuid.</summary>
    public Guid? PreviousDesignationId { get; set; }

    /// <summary>New designation uuid.</summary>
    public Guid? NewDesignationId { get; set; }

    /// <summary>Previous branch uuid.</summary>
    public Guid? PreviousBranchId { get; set; }

    /// <summary>New branch uuid.</summary>
    public Guid? NewBranchId { get; set; }

    /// <summary>Notes on transition.</summary>
    public string? Notes { get; set; }
}
