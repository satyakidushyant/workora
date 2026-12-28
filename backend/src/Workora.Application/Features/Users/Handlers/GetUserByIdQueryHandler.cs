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
/// Handler for <see cref="GetUserByIdQuery"/>.
/// </summary>
public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, ApiResponse<UserDetailDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetUserByIdQueryHandler"/> class.
    /// </summary>
    /// <param name="userRepository">The user repository.</param>
    /// <param name="mapper">The mapper instance.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    public GetUserByIdQueryHandler(IUserRepository userRepository, IMapper mapper, IEntityIdResolver ids)
    {
        _ids = ids;
        _userRepository = userRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<UserDetailDto>> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUuidAsync(request.Id, cancellationToken);
        if (user == null)
        {
            return ApiResponse<UserDetailDto>.Fail(UserMessages.NotFound);
        }

        var dto = _mapper.Map<UserDetailDto>(user);
        dto.EmployeeId = await _ids.FindUuidAsync<Employee>(user.EmployeeId, cancellationToken);
        return ApiResponse<UserDetailDto>.Success(dto);
    }
}
