using AutoMapper;
using MediatR;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Application.Features.Helpdesk.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Handlers;

/// <summary>
/// Handler for <see cref="GetTicketByIdQuery"/>.
/// </summary>
public class GetTicketByIdQueryHandler : IRequestHandler<GetTicketByIdQuery, ApiResponse<HelpdeskTicketDto>>
{
    private readonly IHelpdeskTicketRepository _ticketRepository;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public GetTicketByIdQueryHandler(IHelpdeskTicketRepository ticketRepository, IMapper mapper)
    {
        _ticketRepository = ticketRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HelpdeskTicketDto>> Handle(GetTicketByIdQuery request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetWithCommentsAsync(request.TicketId, cancellationToken);
        if (ticket == null)
        {
            return ApiResponse<HelpdeskTicketDto>.Fail(ResponseMessage.TicketNotFound.GetDescription());
        }

        var dto = _mapper.Map<HelpdeskTicketDto>(ticket);
        return ApiResponse<HelpdeskTicketDto>.Success(dto);
    }
}
