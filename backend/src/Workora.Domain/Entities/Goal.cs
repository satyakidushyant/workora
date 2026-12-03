using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>Something an employee aims to achieve, with progress.</summary>
public class Goal : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company (the employee's).</summary>
    public int CompanyId { get; private set; }

    /// <summary>Whose goal.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Whose goal.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Title.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>Details.</summary>
    public string? Description { get; private set; }

    /// <summary>By when.</summary>
    public DateOnly TargetDate { get; private set; }

    /// <summary>0 to 100.</summary>
    public int ProgressPercentage { get; private set; }

    /// <summary>In progress, completed or cancelled.</summary>
    public GoalStatus Status { get; private set; } = GoalStatus.InProgress;

    /// <summary>Note with the last progress update.</summary>
    public string? ProgressNote { get; private set; }

    /// <summary>When progress was last updated.</summary>
    public DateTimeOffset? ProgressUpdatedAt { get; private set; }

    /// <summary>When it reached 100%.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Who set the goal, as shown then.</summary>
    public string SetByName { get; private set; } = string.Empty;

    private Goal() { }

    /// <summary>Sets a goal.</summary>
    public static Goal Create(int companyId, int employeeId, string title, string? description, DateOnly targetDate, string setByName)
    {
        var goal = new Goal { CompanyId = companyId, EmployeeId = employeeId, SetByName = setByName, IsActive = true };
        goal.Set(title, description, targetDate);
        return goal;
    }

    /// <summary>Changes the title, details or date.</summary>
    public void Edit(string title, string? description, DateOnly targetDate)
    {
        EnsureNotCancelled();
        Set(title, description, targetDate);
    }

    /// <summary>Records progress; 100% completes the goal, less reopens it.</summary>
    public void UpdateProgress(int percentage, string? note, DateTimeOffset at)
    {
        EnsureNotCancelled();
        if (percentage is < 0 or > 100) throw new DomainException(PerformanceMessages.ProgressGoesFrom0To100);
        ProgressPercentage = percentage;
        ProgressNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        ProgressUpdatedAt = at;
        if (percentage == 100)
        {
            if (Status != GoalStatus.Completed) CompletedAt = at;
            Status = GoalStatus.Completed;
        }
        else
        {
            Status = GoalStatus.InProgress;
            CompletedAt = null;
        }
    }

    /// <summary>Drops the goal.</summary>
    public void Cancel()
    {
        EnsureNotCancelled();
        Status = GoalStatus.Cancelled;
    }

    private void EnsureNotCancelled()
    {
        if (Status == GoalStatus.Cancelled) throw new DomainException(PerformanceMessages.GoalIsCancelled);
    }

    private void Set(string title, string? description, DateOnly targetDate)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException(PerformanceMessages.EnterTitle);
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        TargetDate = targetDate;
    }
}
