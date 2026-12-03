using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>A review round (for example "H2 2026") in which chosen employees are appraised.</summary>
public class PerformanceCycle : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company the cycle belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Name, unique in the company.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>First day of the period being reviewed.</summary>
    public DateOnly PeriodStart { get; private set; }

    /// <summary>Last day of the period being reviewed.</summary>
    public DateOnly PeriodEnd { get; private set; }

    /// <summary>When the reviews should be done.</summary>
    public DateOnly DueDate { get; private set; }

    /// <summary>Open or closed.</summary>
    public PerformanceCycleStatus Status { get; private set; } = PerformanceCycleStatus.Open;

    /// <summary>When it was closed.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    private PerformanceCycle() { }

    /// <summary>Reviews can still change.</summary>
    public bool IsOpen => Status == PerformanceCycleStatus.Open;

    /// <summary>Opens a cycle.</summary>
    public static PerformanceCycle Create(int companyId, string name, DateOnly periodStart, DateOnly periodEnd, DateOnly dueDate)
    {
        var cycle = new PerformanceCycle { CompanyId = companyId, IsActive = true };
        cycle.Set(name, periodStart, periodEnd, dueDate);
        return cycle;
    }

    /// <summary>Changes the name or dates of an open cycle.</summary>
    public void Edit(string name, DateOnly periodStart, DateOnly periodEnd, DateOnly dueDate)
    {
        EnsureOpen();
        Set(name, periodStart, periodEnd, dueDate);
    }

    /// <summary>Closes the cycle (the caller checks every review is final).</summary>
    public void Close(DateTimeOffset at)
    {
        EnsureOpen();
        Status = PerformanceCycleStatus.Closed;
        ClosedAt = at;
    }

    /// <summary>Throws when the cycle is closed.</summary>
    public void EnsureOpen()
    {
        if (!IsOpen) throw new DomainException(PerformanceMessages.CycleIsClosed);
    }

    private void Set(string name, DateOnly periodStart, DateOnly periodEnd, DateOnly dueDate)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException(PerformanceMessages.EnterNameForCycle);
        if (periodEnd < periodStart) throw new DomainException(PerformanceMessages.PeriodCannotEndBeforeItStarts);
        if (dueDate < periodStart) throw new DomainException(PerformanceMessages.ReviewsCannotBeDueBeforePeriod);
        Name = name.Trim();
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        DueDate = dueDate;
    }
}
