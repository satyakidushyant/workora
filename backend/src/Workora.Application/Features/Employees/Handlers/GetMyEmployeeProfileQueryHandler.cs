using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Common;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Handlers;

/// <summary>
/// Handler for <see cref="GetMyEmployeeProfileQuery"/>.
/// </summary>
public class GetMyEmployeeProfileQueryHandler : IRequestHandler<GetMyEmployeeProfileQuery, ApiResponse<EmployeeDetailDto>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyEmployeeProfileQueryHandler"/> class.
    /// </summary>
    public GetMyEmployeeProfileQueryHandler(
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<EmployeeDetailDto>> Handle(GetMyEmployeeProfileQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId == null)
        {
            return ApiResponse<EmployeeDetailDto>.Fail(UserMessages.ContextUnavailable);
        }

        var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken);
        if (user == null)
        {
            return ApiResponse<EmployeeDetailDto>.Fail(UserMessages.NotFound);
        }

        var employee = await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<EmployeeDetailDto>.Fail(EmployeeMessages.NoEmployeeLinkedToUser);
        }

        var dto = await _mapper.Map<EmployeeDetailDto>(employee).WithUuidsAsync(employee, _ids, cancellationToken);
        return ApiResponse<EmployeeDetailDto>.Success(dto);
    }
}
