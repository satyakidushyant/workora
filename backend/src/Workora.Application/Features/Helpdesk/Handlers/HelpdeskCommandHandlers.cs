using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Application.Features.Helpdesk.Common;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Handlers;

/// <summary>Handler for the helpdesk commands.</summary>
public class HelpdeskCommandHandlers :
    IRequestHandler<CreateTicketCommand, ApiResponse<TicketDetailDto>>,
    IRequestHandler<TriageTicketCommand, ApiResponse<TicketDetailDto>>,
    IRequestHandler<AssignTicketCommand, ApiResponse<TicketDetailDto>>,
    IRequestHandler<MoveTicketCommand, ApiResponse<TicketDetailDto>>,
    IRequestHandler<AddTicketCommentCommand, ApiResponse<TicketDetailDto>>
{
    private readonly IHelpdeskTicketRepository _tickets;
    private readonly IEmployeeRepository _employees;
    private readonly IHelpdeskActorResolver _actors;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotifier _notifier;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public HelpdeskCommandHandlers(IHelpdeskTicketRepository tickets, IEmployeeRepository employees, IHelpdeskActorResolver actors,
        IDateTimeProvider clock, IUnitOfWork unitOfWork, ITenantContext tenant, INotifier notifier, IEntityIdResolver ids)
    {
        _ids = ids;
        _tickets = tickets;
        _employees = employees;
        _actors = actors;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<TicketDetailDto> FieldFail(string field, string message) =>
        ApiResponse<TicketDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private static ApiResponse<TicketDetailDto> NotFound() => ApiResponse<TicketDetailDto>.Fail(HelpdeskMessages.TicketNotFound);

    private static ApiResponse<TicketDetailDto> NotAllowed() => ApiResponse<TicketDetailDto>.Fail(HelpdeskMessages.ActionNotAllowed);

    private static string NameOf(Employee e) => $"{e.FirstName} {e.LastName}".Trim();

    private async Task<(HelpdeskTicket? Ticket, HelpdeskActor Actor)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var ticket = await _tickets.GetDetailAsync(await _ids.IdOrNoMatchAsync<HelpdeskTicket>(id, cancellationToken), cancellationToken);
        return (ticket != null && actor.CanSee(ticket) ? ticket : null, actor);
    }

    private async Task<ApiResponse<TicketDetailDto>> SavedAsync(HelpdeskTicket ticket, HelpdeskActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _tickets.GetDetailAsync(ticket.Id, cancellationToken);
        return ApiResponse<TicketDetailDto>.Success(TicketDetailDto.From(saved!, actor), message);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TicketDetailDto>> Handle(CreateTicketCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (actor.EmployeeId == null)
            return ApiResponse<TicketDetailDto>.Fail(HelpdeskMessages.OnlyEmployeesCanRaise);
        var employee = await _employees.GetByIdAsync(actor.EmployeeId.Value, cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (employee == null || (companyId.HasValue && employee.CompanyId != companyId))
            return ApiResponse<TicketDetailDto>.Fail(HelpdeskMessages.OnlyEmployeesCanRaise);

        var number = await _tickets.NextNumberAsync(employee.CompanyId, Today.Year, cancellationToken);
        var ticket = HelpdeskTicket.Create(employee.CompanyId, number, employee.Id, request.Category, request.Subject, request.Description, request.Priority);
        ticket.AddComment(TicketCommentKind.Activity, actor.UserId, actor.Name, HelpdeskMessages.RaisedTicket);
        await _tickets.AddAsync(ticket, cancellationToken);
        return await SavedAsync(ticket, actor, HelpdeskMessages.TicketRaised, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TicketDetailDto>> Handle(TriageTicketCommand request, CancellationToken cancellationToken)
    {
        var (ticket, actor) = await LoadAsync(request.Id, cancellationToken);
        if (ticket == null) return NotFound();
        if (!actor.Actions(ticket).Triage) return NotAllowed();

        var lines = new List<string>();
        if (request.Category != ticket.Category) lines.Add(string.Format(HelpdeskMessages.ChangedCategoryFormat, request.Category));
        if (request.Priority != ticket.Priority) lines.Add(string.Format(HelpdeskMessages.ChangedPriorityFormat, request.Priority));
        ticket.Triage(request.Category, request.Priority);
        foreach (var line in lines)
            ticket.AddComment(TicketCommentKind.Activity, actor.UserId, actor.Name, line);
        return await SavedAsync(ticket, actor, HelpdeskMessages.TicketUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TicketDetailDto>> Handle(AssignTicketCommand request, CancellationToken cancellationToken)
    {
        var (ticket, actor) = await LoadAsync(request.Id, cancellationToken);
        if (ticket == null) return NotFound();
        var can = actor.Actions(ticket);
        var assigneeId = await _ids.FilterIdAsync<Employee>(request.AssigneeId, cancellationToken);
        var taking = assigneeId == null || assigneeId == actor.EmployeeId;
        if (taking ? !can.Take : !can.Assign) return NotAllowed();

        var id = assigneeId ?? actor.EmployeeId!.Value;
        if (id == ticket.AssignedToEmployeeId)
            return FieldFail("assigneeId", HelpdeskMessages.AlreadyAssignedToThem);
        if (id == ticket.RaisedByEmployeeId)
            return FieldFail("assigneeId", HelpdeskMessages.CannotAssignToRaiser);
        var agent = await _employees.GetByIdAsync(id, cancellationToken);
        if (agent == null || agent.CompanyId != ticket.CompanyId)
            return FieldFail("assigneeId", HelpdeskMessages.ChooseAgentOfThisCompany);
        if (agent.TerminationDate.HasValue && agent.TerminationDate.Value < Today)
            return FieldFail("assigneeId", HelpdeskMessages.AgentHasLeft);

        ticket.Assign(agent.Id);
        await _notifier.NotifyAsync(NotificationRecipients.Employees(agent.Id),
            NotificationTexts.TicketAssigned(ticket.TicketNumber, ticket.Subject, ticket.Uuid), cancellationToken);
        ticket.AddComment(TicketCommentKind.Activity, actor.UserId, actor.Name,
            taking ? HelpdeskMessages.TookTicket : string.Format(HelpdeskMessages.AssignedToFormat, NameOf(agent)));
        return await SavedAsync(ticket, actor, HelpdeskMessages.TicketAssigned, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TicketDetailDto>> Handle(MoveTicketCommand request, CancellationToken cancellationToken)
    {
        var (ticket, actor) = await LoadAsync(request.Id, cancellationToken);
        if (ticket == null) return NotFound();

        var can = actor.Actions(ticket);
        var now = _clock.UtcNow;
        var withdrawing = request.Move == TicketMove.Close && ticket.IsOpen;
        var (allowed, apply, line) = request.Move switch
        {
            TicketMove.Start => (can.Start, (Action)ticket.Start, HelpdeskMessages.StartedWork),
            TicketMove.Resolve => (can.Resolve, () => ticket.Resolve(request.Comment ?? string.Empty, now), HelpdeskMessages.ResolvedIt),
            TicketMove.Reopen => (can.Reopen, ticket.Reopen, HelpdeskMessages.ReopenedIt),
            _ => (can.Close, () => ticket.Close(now), withdrawing ? HelpdeskMessages.WithdrewIt : HelpdeskMessages.ClosedIt)
        };
        if (!allowed) return NotAllowed();

        apply();
        if (request.Move == TicketMove.Resolve)
        {
            await _notifier.NotifyAsync(NotificationRecipients.Employees(ticket.RaisedByEmployeeId),
                NotificationTexts.TicketResolved(ticket.TicketNumber, ticket.Subject), cancellationToken);
        }

        // The resolution, the reopen reason or a closing word goes on the thread as a reply everyone sees.
        ticket.AddComment(TicketCommentKind.Activity, actor.UserId, actor.Name, line);
        if (!string.IsNullOrWhiteSpace(request.Comment))
            ticket.AddComment(TicketCommentKind.Reply, actor.UserId, actor.Name, request.Comment);
        return await SavedAsync(ticket, actor, HelpdeskMessages.StatusUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TicketDetailDto>> Handle(AddTicketCommentCommand request, CancellationToken cancellationToken)
    {
        var (ticket, actor) = await LoadAsync(request.Id, cancellationToken);
        if (ticket == null) return NotFound();
        var can = actor.Actions(ticket);
        if (request.Internal ? !can.Note : !can.Reply) return NotAllowed();

        ticket.AddComment(request.Internal ? TicketCommentKind.InternalNote : TicketCommentKind.Reply, actor.UserId, actor.Name, request.Body);
        return await SavedAsync(ticket, actor, request.Internal ? HelpdeskMessages.NoteAdded : HelpdeskMessages.ReplyAdded, cancellationToken);
    }
}
