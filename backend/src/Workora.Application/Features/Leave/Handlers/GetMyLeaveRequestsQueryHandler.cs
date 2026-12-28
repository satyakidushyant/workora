using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Application.Features.Leave.Common;
using Workora.Application.Features.Leave.DTOs;
using Workora.Application.Features.Leave.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Handlers;

/// <summary>
/// Handler for <see cref="GetMyLeaveRequestsQuery"/>.
/// </summary>
public class GetMyLeaveRequestsQueryHandler : IRequestHandler<GetMyLeaveRequestsQuery, ApiResponse<PagedResponse<LeaveRequestDto>>>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyLeaveRequestsQueryHandler"/> class.
    /// </summary>
    public GetMyLeaveRequestsQueryHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<LeaveRequestDto>>> Handle(GetMyLeaveRequestsQuery request, CancellationToken cancellationToken)
    {
        var employee = await CurrentEmployee.GetAsync(_currentUserService, _userRepository, _employeeRepository, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<PagedResponse<LeaveRequestDto>>.Success(
                new PagedResponse<LeaveRequestDto>([], 0, request.PageNumber, request.PageSize),
                LeaveMessages.YourUserAccountIsNotLinked);
        }

        var items = await _leaveRequestRepository.GetPagedListAsync(
            request.PageNumber, request.PageSize, employee.Id, null, request.Status, null, null, null, cancellationToken);
        var total = await _leaveRequestRepository.GetCountAsync(employee.Id, null, request.Status, null, null, null, cancellationToken);
        var dtos = await _mapper.ToDtosAsync(items, _ids, cancellationToken);
        return ApiResponse<PagedResponse<LeaveRequestDto>>.Success(
            new PagedResponse<LeaveRequestDto>(dtos, total, request.PageNumber, request.PageSize));
    }
}
