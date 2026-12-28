using AutoMapper;
using MediatR;
using Workora.Application.Features.Roles.DTOs;
using Workora.Application.Features.Roles.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Roles.Handlers;

/// <summary>
/// Handler for <see cref="GetRoleByIdQuery"/>.
/// </summary>
public class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, ApiResponse<RoleDetailDto>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetRoleByIdQueryHandler"/> class.
    /// </summary>
    public GetRoleByIdQueryHandler(IRoleRepository roleRepository, IMapper mapper)
    {
        _roleRepository = roleRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<RoleDetailDto>> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByUuidWithPermissionsAsync(request.Id, cancellationToken);
        if (role == null)
        {
            return ApiResponse<RoleDetailDto>.Fail(RoleMessages.NotFound);
        }

        var dto = _mapper.Map<RoleDetailDto>(role);
        return ApiResponse<RoleDetailDto>.Success(dto);
    }
}
