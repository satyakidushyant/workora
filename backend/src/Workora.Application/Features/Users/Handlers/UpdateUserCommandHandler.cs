using AutoMapper;
using MediatR;
using Workora.Application.Features.Users.Commands;
using Workora.Application.Features.Users.Common;
using Workora.Application.Features.Users.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>
/// Handler for <see cref="UpdateUserCommand"/>.
/// </summary>
public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, ApiResponse<UserDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IMapper _mapper;
    private readonly IEmployeeRepository _employeeRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateUserCommandHandler"/> class.
    /// </summary>
    /// <param name="userRepository">The user repository.</param>
    /// <param name="mapper">The mapper instance.</param>
    /// <param name="employeeRepository">The employee repository.</param>
    public UpdateUserCommandHandler(IUserRepository userRepository, IMapper mapper, IEmployeeRepository employeeRepository)
    {
        _userRepository = userRepository;
        _mapper = mapper;
        _employeeRepository = employeeRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<UserDto>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.Id, cancellationToken);
        if (user == null)
        {
            return ApiResponse<UserDto>.Fail(UserMessages.NotFound);
        }

        var employeeId = request.EmployeeId is > 0 ? request.EmployeeId : null;
        if (employeeId != user.EmployeeId)
        {
            Domain.Entities.Employee? linked = null;
            if (employeeId.HasValue)
            {
                var (employee, linkError) = await EmployeeLoginRules.CheckAsync(_employeeRepository, employeeId.Value, user.Id, cancellationToken);
                if (linkError != null)
                {
                    return ApiResponse<UserDto>.Fail(linkError, new List<FieldError> { new("employeeId", linkError) });
                }

                linked = employee;
            }

            if (user.EmployeeId.HasValue)
            {
                var previous = await _employeeRepository.GetByIdAsync(user.EmployeeId.Value, cancellationToken);
                if (previous?.UserId == user.Id)
                {
                    previous.UnlinkUser();
                    _employeeRepository.Update(previous);
                }
            }

            if (linked != null)
            {
                linked.LinkUser(user.Id);
                _employeeRepository.Update(linked);
            }
        }

        user.UpdateProfile(request.FirstName, request.LastName, employeeId);
        _userRepository.Update(user);

        var dto = _mapper.Map<UserDto>(user);
        return ApiResponse<UserDto>.Success(dto);
    }
}
