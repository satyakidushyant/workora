using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.DTOs;
using Workora.Application.Features.Employees.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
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

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyEmployeeProfileQueryHandler"/> class.
    /// </summary>
    public GetMyEmployeeProfileQueryHandler(
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IMapper mapper)
    {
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
            return ApiResponse<EmployeeDetailDto>.Fail(ResponseMessage.UserContextUnavailable.GetDescription());
        }

        var user = await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken);
        if (user == null)
        {
            return ApiResponse<EmployeeDetailDto>.Fail(ResponseMessage.UserNotFound.GetDescription());
        }

        var employee = await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (employee == null)
        {
            return ApiResponse<EmployeeDetailDto>.Fail(ResponseMessage.NoEmployeeLinkedToUser.GetDescription());
        }

        var dto = _mapper.Map<EmployeeDetailDto>(employee);
        return ApiResponse<EmployeeDetailDto>.Success(dto);
    }
}
