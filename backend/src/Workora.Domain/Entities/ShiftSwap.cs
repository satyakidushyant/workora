using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// An employee's request to swap shifts with a colleague of the same company for one day (FR-20.2).
/// The colleague accepts first, then HR approves and the roster changes for that day only.
/// </summary>
public class ShiftSwap : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Gets the company of both employees.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the employee who asked.</summary>
    public int RequesterId { get; private set; }

    /// <summary>Gets the employee who asked.</summary>
    public Employee Requester { get; private set; } = null!;

    /// <summary>Gets the colleague asked to swap.</summary>
    public int ColleagueId { get; private set; }

    /// <summary>Gets the colleague asked to swap.</summary>
    public Employee Colleague { get; private set; } = null!;

    /// <summary>Gets the day swapped.</summary>
    public DateOnly SwapDate { get; private set; }

    /// <summary>Gets the requester's shift that day when asked (the colleague works it after the swap).</summary>
    public int RequesterShiftId { get; private set; }

    /// <summary>Gets the requester's shift that day when asked.</summary>
    public Shift RequesterShift { get; private set; } = null!;

    /// <summary>Gets the colleague's shift that day when asked (the requester works it after the swap).</summary>
    public int ColleagueShiftId { get; private set; }

    /// <summary>Gets the colleague's shift that day when asked.</summary>
    public Shift ColleagueShift { get; private set; } = null!;

    /// <summary>Gets why the requester wants the swap.</summary>
    public string Reason { get; private set; } = null!;

    /// <summary>Gets where the request stands.</summary>
    public ShiftSwapStatus Status { get; private set; } = ShiftSwapStatus.WithColleague;

    /// <summary>Gets when it was asked.</summary>
    public DateTimeOffset RequestedAt { get; private set; }

    /// <summary>Gets when the colleague answered.</summary>
    public DateTimeOffset? ColleagueAnsweredAt { get; private set; }

    /// <summary>Gets the colleague's note.</summary>
    public string? ColleagueNote { get; private set; }

    /// <summary>Gets who in HR decided.</summary>
    public string? DecidedByName { get; private set; }

    /// <summary>Gets when HR decided or the requester withdrew.</summary>
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Gets HR's note.</summary>
    public string? DecisionNote { get; private set; }

    /// <summary>Gets whether the request still waits for the colleague or HR.</summary>
    public bool IsOpen => Status is ShiftSwapStatus.WithColleague or ShiftSwapStatus.WithHr;

    private ShiftSwap() { }

    /// <summary>Creates a request waiting for the colleague.</summary>
    public static ShiftSwap Create(int companyId, int requesterId, int colleagueId, DateOnly swapDate, int requesterShiftId, int colleagueShiftId,
        string reason, DateTimeOffset at) => new()
    {
        CompanyId = companyId,
        RequesterId = requesterId,
        ColleagueId = colleagueId,
        SwapDate = swapDate,
        RequesterShiftId = requesterShiftId,
        ColleagueShiftId = colleagueShiftId,
        Reason = reason,
        Status = ShiftSwapStatus.WithColleague,
        RequestedAt = at,
        IsActive = true
    };

    /// <summary>The colleague accepts; HR decides next.</summary>
    public void Accept(string? note, DateTimeOffset at)
    {
        if (Status != ShiftSwapStatus.WithColleague) throw new DomainException(ShiftSwapMessages.NotWithColleague);
        Status = ShiftSwapStatus.WithHr;
        ColleagueAnsweredAt = at;
        ColleagueNote = note;
    }

    /// <summary>The colleague declines.</summary>
    public void Decline(string? note, DateTimeOffset at)
    {
        if (Status != ShiftSwapStatus.WithColleague) throw new DomainException(ShiftSwapMessages.NotWithColleague);
        Status = ShiftSwapStatus.Declined;
        ColleagueAnsweredAt = at;
        ColleagueNote = note;
    }

    /// <summary>HR approves a request the colleague accepted.</summary>
    public void Approve(string decidedBy, string? note, DateTimeOffset at)
    {
        if (Status != ShiftSwapStatus.WithHr) throw new DomainException(ShiftSwapMessages.NotWithHr);
        Status = ShiftSwapStatus.Approved;
        DecidedByName = decidedBy;
        DecidedAt = at;
        DecisionNote = note;
    }

    /// <summary>HR rejects an open request.</summary>
    public void Reject(string decidedBy, string? note, DateTimeOffset at)
    {
        if (!IsOpen) throw new DomainException(ShiftSwapMessages.NotOpen);
        Status = ShiftSwapStatus.Rejected;
        DecidedByName = decidedBy;
        DecidedAt = at;
        DecisionNote = note;
    }

    /// <summary>The requester withdraws an open request.</summary>
    public void Cancel(DateTimeOffset at)
    {
        if (!IsOpen) throw new DomainException(ShiftSwapMessages.NotOpen);
        Status = ShiftSwapStatus.Cancelled;
        DecidedAt = at;
    }
}
