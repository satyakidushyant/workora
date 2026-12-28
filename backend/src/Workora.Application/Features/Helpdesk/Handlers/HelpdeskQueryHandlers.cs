using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Helpdesk.Common;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Application.Features.Helpdesk.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Handlers;

/// <summary>Handler for the helpdesk queries.</summary>
public class HelpdeskQueryHandlers :
    IRequestHandler<GetTicketQueueQuery, ApiResponse<TicketPageDto>>,
    IRequestHandler<GetMyTicketsQuery, ApiResponse<IReadOnlyList<TicketDto>>>,
    IRequestHandler<GetTicketQuery, ApiResponse<TicketDetailDto>>
{
    private readonly IHelpdeskTicketRepository _tickets;
    private readonly IHelpdeskActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public HelpdeskQueryHandlers(IHelpdeskTicketRepository tickets, IHelpdeskActorResolver actors, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _tickets = tickets;
        _actors = actors;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TicketPageDto>> Handle(GetTicketQueueQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        var assignee = request.MineOnly ? actor.EmployeeId ?? -1 : await _ids.FilterIdAsync<Employee>(request.AssigneeId, cancellationToken);
        var filter = new TicketFilter(request.Status, request.OpenOnly, request.UnassignedOnly, request.Category, request.Priority, assignee, request.SearchTerm);
        var (items, total) = await _tickets.GetPagedAsync(companyId, filter, request.PageNumber, request.PageSize, cancellationToken);
        var (unassigned, open, mine) = await _tickets.CountAsync(companyId, actor.EmployeeId, cancellationToken);
        return ApiResponse<TicketPageDto>.Success(new TicketPageDto(items.Select(t => TicketDto.From(t, actor)).ToList(),
            total, request.PageNumber, request.PageSize, new TicketCountsDto(unassigned, open, mine)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<TicketDto>>> Handle(GetMyTicketsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        IReadOnlyList<HelpdeskTicket> items = actor.EmployeeId is not int employeeId ? new List<HelpdeskTicket>()
            : request.View == MyTicketsView.Assigned ? await _tickets.GetAssignedToAsync(employeeId, cancellationToken)
            : await _tickets.GetRaisedByAsync(employeeId, cancellationToken);
        return ApiResponse<IReadOnlyList<TicketDto>>.Success(items.Select(t => TicketDto.From(t, actor)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TicketDetailDto>> Handle(GetTicketQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var ticket = await _tickets.GetDetailAsync(await _ids.IdOrNoMatchAsync<HelpdeskTicket>(request.Id, cancellationToken), cancellationToken);
        return ticket == null || !actor.CanSee(ticket)
            ? ApiResponse<TicketDetailDto>.Fail(HelpdeskMessages.TicketNotFound)
            : ApiResponse<TicketDetailDto>.Success(TicketDetailDto.From(ticket, actor));
    }
}
