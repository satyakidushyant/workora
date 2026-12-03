using AutoMapper;
using MediatR;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Handlers;

/// <summary>
/// Handler for <see cref="ResolveTicketCommand"/>.
/// </summary>
public class ResolveTicketCommandHandler : IRequestHandler<ResolveTicketCommand, ApiResponse<HelpdeskTicketDto>>
{
    private readonly IHelpdeskTicketRepository _ticketRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public ResolveTicketCommandHandler(
        IHelpdeskTicketRepository ticketRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _ticketRepository = ticketRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HelpdeskTicketDto>> Handle(ResolveTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId, cancellationToken);
        if (ticket == null)
        {
            return ApiResponse<HelpdeskTicketDto>.Fail(HelpdeskMessages.TicketNotFound);
        }

        ticket.Resolve(request.ResolutionNotes);
        _ticketRepository.Update(ticket);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var fullyLoaded = await _ticketRepository.GetWithCommentsAsync(ticket.Id, cancellationToken);
        var dto = _mapper.Map<HelpdeskTicketDto>(fullyLoaded ?? ticket);
        return ApiResponse<HelpdeskTicketDto>.Success(dto, HelpdeskMessages.TicketResolved);
    }
}
