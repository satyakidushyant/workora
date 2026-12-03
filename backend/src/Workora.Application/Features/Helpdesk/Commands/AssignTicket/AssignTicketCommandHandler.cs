using AutoMapper;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Helpdesk.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Helpdesk.Commands.AssignTicket;

/// <summary>
/// Handler for <see cref="AssignTicketCommand"/>.
/// </summary>
public class AssignTicketCommandHandler : IRequestHandler<AssignTicketCommand, ApiResponse<HelpdeskTicketDto>>
{
    private readonly IHelpdeskTicketRepository _ticketRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public AssignTicketCommandHandler(
        IHelpdeskTicketRepository ticketRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _ticketRepository = ticketRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<HelpdeskTicketDto>> Handle(AssignTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId, cancellationToken);
        if (ticket == null)
        {
            return ApiResponse<HelpdeskTicketDto>.Fail(ResponseMessage.TicketNotFound.GetDescription());
        }

        var assignee = await _employeeRepository.GetByIdAsync(request.AssignedToEmployeeId, cancellationToken);
        if (assignee == null)
        {
            return ApiResponse<HelpdeskTicketDto>.Fail(ResponseMessage.EmployeeNotFound.GetDescription());
        }

        ticket.Assign(request.AssignedToEmployeeId);
        _ticketRepository.Update(ticket);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var fullyLoaded = await _ticketRepository.GetWithCommentsAsync(ticket.Id, cancellationToken);
        var dto = _mapper.Map<HelpdeskTicketDto>(fullyLoaded ?? ticket);
        return ApiResponse<HelpdeskTicketDto>.Success(dto, ResponseMessage.TicketAssigned.GetDescription());
    }
}
