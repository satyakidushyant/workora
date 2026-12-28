using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Users.DTOs;
using Workora.Application.Features.Users.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>
/// Handler for <see cref="GetMyAccountQuery"/>.
/// </summary>
public class GetMyAccountQueryHandler : IRequestHandler<GetMyAccountQuery, ApiResponse<UserDetailDto>>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetMyAccountQueryHandler"/> class.
    /// </summary>
    /// <param name="currentUserService">The current user service.</param>
    /// <param name="userRepository">The user repository.</param>
    /// <param name="mapper">The mapper instance.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    public GetMyAccountQueryHandler(
        ICurrentUserService currentUserService,
        IUserRepository userRepository,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<UserDetailDto>> Handle(GetMyAccountQuery request, CancellationToken cancellationToken)
    {
        var userUuid = _currentUserService.UserId;
        if (!userUuid.HasValue)
        {
            return ApiResponse<UserDetailDto>.Fail(UserMessages.IdentityUnresolved);
        }

        var user = await _userRepository.GetByUuidAsync(userUuid.Value, cancellationToken);
        if (user == null)
        {
            return ApiResponse<UserDetailDto>.Fail(UserMessages.NotFound);
        }

        var dto = _mapper.Map<UserDetailDto>(user);
        dto.EmployeeId = await _ids.FindUuidAsync<Employee>(user.EmployeeId, cancellationToken);
        return ApiResponse<UserDetailDto>.Success(dto);
    }
}
