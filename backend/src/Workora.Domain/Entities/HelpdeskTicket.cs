using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>An employee's HR, payroll or IT request, handled by a helpdesk agent, with its thread.</summary>
public class HelpdeskTicket : TenantAuditableEntity, ICompanyScoped
{
    /// <summary>Company.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Number shown to people, unique per company (TKT-2026-0001).</summary>
    public string TicketNumber { get; private set; } = string.Empty;

    /// <summary>Employee who raised it.</summary>
    public int RaisedByEmployeeId { get; private set; }

    /// <summary>Employee who raised it.</summary>
    public Employee RaisedByEmployee { get; private set; } = null!;

    /// <summary>Agent handling it.</summary>
    public int? AssignedToEmployeeId { get; private set; }

    /// <summary>Agent handling it.</summary>
    public Employee? AssignedToEmployee { get; private set; }

    /// <summary>What it is about.</summary>
    public TicketCategory Category { get; private set; }

    /// <summary>Short subject.</summary>
    public string Subject { get; private set; } = string.Empty;

    /// <summary>The problem in the employee's words.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>How urgent it is.</summary>
    public TicketPriority Priority { get; private set; }

    /// <summary>Where it is.</summary>
    public TicketStatus Status { get; private set; }

    /// <summary>When it was last resolved.</summary>
    public DateTimeOffset? ResolvedAt { get; private set; }

    /// <summary>How it was solved (the latest resolution).</summary>
    public string? ResolutionNotes { get; private set; }

    /// <summary>When it was closed.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    private readonly List<HelpdeskTicketComment> _comments = new();

    /// <summary>Replies, internal notes and activity, oldest first.</summary>
    public IReadOnlyCollection<HelpdeskTicketComment> Comments => _comments.AsReadOnly();

    private HelpdeskTicket() { }

    /// <summary>Raises a ticket; it waits in the queue until an agent takes it.</summary>
    public static HelpdeskTicket Create(int companyId, string ticketNumber, int raisedByEmployeeId, TicketCategory category,
        string subject, string description, TicketPriority priority)
    {
        if (string.IsNullOrWhiteSpace(subject)) throw new DomainException(HelpdeskMessages.SubjectIsRequired);
        if (string.IsNullOrWhiteSpace(description)) throw new DomainException(HelpdeskMessages.DescriptionIsRequired);
        return new HelpdeskTicket
        {
            CompanyId = companyId,
            TicketNumber = ticketNumber,
            RaisedByEmployeeId = raisedByEmployeeId,
            Category = category,
            Subject = subject.Trim(),
            Description = description.Trim(),
            Priority = priority,
            Status = TicketStatus.Open
        };
    }

    /// <summary>Not resolved or closed: someone still has to act.</summary>
    public bool IsOpen => Status is TicketStatus.Open or TicketStatus.Assigned or TicketStatus.InProgress;

    /// <summary>Readable status.</summary>
    public static string Label(TicketStatus s) => s switch
    {
        TicketStatus.Open => "waiting for an agent",
        TicketStatus.Assigned => "assigned",
        TicketStatus.InProgress => "in progress",
        TicketStatus.Resolved => "resolved",
        _ => "closed"
    };

    private void RequireOpen()
    {
        if (!IsOpen) throw new DomainException(Status == TicketStatus.Closed ? HelpdeskMessages.TicketIsClosed : string.Format(HelpdeskMessages.TicketIsNotFormat, "open"));
    }

    /// <summary>Changes the category and priority while someone still has to act.</summary>
    public void Triage(TicketCategory category, TicketPriority priority)
    {
        RequireOpen();
        Category = category;
        Priority = priority;
    }

    /// <summary>Gives the ticket to an agent; it waits for them to start.</summary>
    public void Assign(int employeeId)
    {
        RequireOpen();
        if (employeeId == RaisedByEmployeeId) throw new DomainException(HelpdeskMessages.CannotAssignToRaiser);
        AssignedToEmployeeId = employeeId;
        Status = TicketStatus.Assigned;
    }

    /// <summary>The agent starts work.</summary>
    public void Start()
    {
        if (Status != TicketStatus.Assigned) throw new DomainException(string.Format(HelpdeskMessages.TicketIsNotFormat, Label(TicketStatus.Assigned)));
        Status = TicketStatus.InProgress;
    }

    /// <summary>The agent says how it was solved; the employee confirms by closing it, or reopens it.</summary>
    public void Resolve(string notes, DateTimeOffset at)
    {
        RequireOpen();
        if (!AssignedToEmployeeId.HasValue) throw new DomainException(HelpdeskMessages.OnlyAssignedTicketCanBeResolved);
        if (string.IsNullOrWhiteSpace(notes)) throw new DomainException(HelpdeskMessages.ResolutionIsRequired);
        Status = TicketStatus.Resolved;
        ResolvedAt = at;
        ResolutionNotes = notes.Trim();
    }

    /// <summary>The problem is still there: back to the agent (or the queue when nobody has it).</summary>
    public void Reopen()
    {
        if (Status != TicketStatus.Resolved) throw new DomainException(HelpdeskMessages.OnlyResolvedCanBeReopened);
        Status = AssignedToEmployeeId.HasValue ? TicketStatus.InProgress : TicketStatus.Open;
        ResolvedAt = null;
    }

    /// <summary>Closes the ticket: confirmed after resolution, or withdrawn while open.</summary>
    public void Close(DateTimeOffset at)
    {
        if (Status == TicketStatus.Closed) throw new DomainException(HelpdeskMessages.TicketIsClosed);
        Status = TicketStatus.Closed;
        ClosedAt = at;
    }

    /// <summary>Adds a reply, an internal note or an activity line.</summary>
    public HelpdeskTicketComment AddComment(TicketCommentKind kind, int? authorUserId, string authorName, string body)
    {
        var comment = HelpdeskTicketComment.Create(Id, kind, authorUserId, authorName, body);
        _comments.Add(comment);
        return comment;
    }
}
