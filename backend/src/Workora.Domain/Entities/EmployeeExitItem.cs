using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>One clearance step of an exit.</summary>
public class EmployeeExitItem : TenantEntity
{
    /// <summary>Gets the exit.</summary>
    public int EmployeeExitId { get; private set; }

    /// <summary>Gets who answers for it.</summary>
    public ExitClearanceArea Area { get; private set; }

    /// <summary>Gets what must be done.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>Gets the position in the list.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Gets whether it is done.</summary>
    public bool IsDone { get; private set; }

    /// <summary>Gets who ticked it.</summary>
    public string? DoneByName { get; private set; }

    /// <summary>Gets when it was ticked.</summary>
    public DateTimeOffset? DoneAt { get; private set; }

    /// <summary>Gets a note on it.</summary>
    public string? Note { get; private set; }

    private EmployeeExitItem() { }

    /// <summary>Creates an open step.</summary>
    public static EmployeeExitItem Create(ExitClearanceArea area, string title, int sortOrder) =>
        new() { Area = area, Title = title, SortOrder = sortOrder };

    /// <summary>Ticks or unticks it.</summary>
    public void Mark(bool done, string by, string? note, DateTimeOffset now)
    {
        IsDone = done;
        DoneByName = done ? by : null;
        DoneAt = done ? now : null;
        Note = note;
    }
}
