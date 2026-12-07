using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// A proposed change to an employee's monthly basic salary from a date. A manager (or HR or finance) proposes it, HR reviews it and finance
/// approves it; approval ends the salary in force the day before and starts the new one.
/// </summary>
public class SalaryRevision : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Gets the company of the employee.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the employee whose salary changes.</summary>
    public int EmployeeId { get; private set; }

    /// <summary>Gets the employee.</summary>
    public Employee Employee { get; private set; } = null!;

    /// <summary>Gets how the change is stated.</summary>
    public SalaryRevisionKind Kind { get; private set; }

    /// <summary>Gets the percentage or the amount of the change.</summary>
    public decimal Value { get; private set; }

    /// <summary>Gets the monthly basic in force on the date when it was proposed.</summary>
    public decimal CurrentSalary { get; private set; }

    /// <summary>Gets the new monthly basic.</summary>
    public decimal NewSalary { get; private set; }

    /// <summary>Gets the salary structure in force on the date when it was proposed.</summary>
    public int CurrentStructureId { get; private set; }

    /// <summary>Gets the salary structure in force.</summary>
    public SalaryStructure CurrentStructure { get; private set; } = null!;

    /// <summary>Gets the salary structure to move to, or null to keep the current one.</summary>
    public int? NewStructureId { get; private set; }

    /// <summary>Gets the salary structure to move to.</summary>
    public SalaryStructure? NewStructure { get; private set; }

    /// <summary>Gets the first day of the new salary; it may be in the past while that month is not paid.</summary>
    public DateOnly EffectiveFrom { get; private set; }

    /// <summary>Gets why the salary changes.</summary>
    public string Reason { get; private set; } = null!;

    /// <summary>Gets where the revision is.</summary>
    public SalaryRevisionStatus Status { get; private set; }

    /// <summary>Gets the user who proposed it.</summary>
    public Guid? ProposedByUserId { get; private set; }

    /// <summary>Gets the employee record of the proposer, if any.</summary>
    public int? ProposedByEmployeeId { get; private set; }

    /// <summary>Gets the proposer's name.</summary>
    public string ProposedByName { get; private set; } = null!;

    /// <summary>Gets when it was proposed.</summary>
    public DateTimeOffset ProposedAt { get; private set; }

    /// <summary>Gets who reviewed it for HR.</summary>
    public string? HrReviewedByName { get; private set; }

    /// <summary>Gets when HR reviewed it.</summary>
    public DateTimeOffset? HrReviewedAt { get; private set; }

    /// <summary>Gets HR's note.</summary>
    public string? HrNote { get; private set; }

    /// <summary>Gets who approved, rejected or withdrew it.</summary>
    public string? DecidedByName { get; private set; }

    /// <summary>Gets when it was approved, rejected or withdrawn.</summary>
    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Gets the approval note or the reason for rejecting it.</summary>
    public string? DecisionNote { get; private set; }

    /// <summary>Gets whether a decision is still to come.</summary>
    public bool IsPending => Status is SalaryRevisionStatus.PendingHr or SalaryRevisionStatus.PendingFinance;

    /// <summary>Arrears worked out on approval for months already paid at the old salary.</summary>
    public List<SalaryArrear> Arrears { get; private set; } = new();

    /// <summary>Adds the arrears worked out on approval.</summary>
    public void AddArrears(IEnumerable<SalaryArrear> arrears) => Arrears.AddRange(arrears);

    private SalaryRevision() { }

    /// <summary>
    /// Proposes a revision. When the proposer reviews for HR (<paramref name="reviewedByProposer"/>), it goes straight to finance.
    /// </summary>
    public static SalaryRevision Propose(int companyId, int employeeId, SalaryRevisionKind kind, decimal value, decimal currentSalary, decimal newSalary,
        int currentStructureId, int? newStructureId, DateOnly effectiveFrom, string reason, Guid? proposedByUserId, int? proposedByEmployeeId,
        string proposedByName, DateTimeOffset now, bool reviewedByProposer) => new()
    {
        CompanyId = companyId,
        EmployeeId = employeeId,
        Kind = kind,
        Value = value,
        CurrentSalary = currentSalary,
        NewSalary = newSalary,
        CurrentStructureId = currentStructureId,
        NewStructureId = newStructureId,
        EffectiveFrom = effectiveFrom,
        Reason = reason,
        ProposedByUserId = proposedByUserId,
        ProposedByEmployeeId = proposedByEmployeeId,
        ProposedByName = proposedByName,
        ProposedAt = now,
        Status = reviewedByProposer ? SalaryRevisionStatus.PendingFinance : SalaryRevisionStatus.PendingHr,
        HrReviewedByName = reviewedByProposer ? proposedByName : null,
        HrReviewedAt = reviewedByProposer ? now : null,
        IsActive = true
    };

    /// <summary>HR sends it to finance.</summary>
    public void Forward(string by, string? note, DateTimeOffset now)
    {
        Status = SalaryRevisionStatus.PendingFinance;
        HrReviewedByName = by;
        HrReviewedAt = now;
        HrNote = note;
    }

    /// <summary>Finance approves it.</summary>
    public void Approve(string by, string? note, DateTimeOffset now) => Decide(SalaryRevisionStatus.Approved, by, note, now);

    /// <summary>HR or finance rejects it.</summary>
    public void Reject(string by, string reason, DateTimeOffset now) => Decide(SalaryRevisionStatus.Rejected, by, reason, now);

    /// <summary>The proposer withdraws it.</summary>
    public void Cancel(DateTimeOffset now) => Decide(SalaryRevisionStatus.Cancelled, ProposedByName, null, now);

    private void Decide(SalaryRevisionStatus status, string by, string? note, DateTimeOffset now)
    {
        Status = status;
        DecidedByName = by;
        DecidedAt = now;
        DecisionNote = note;
    }
}
