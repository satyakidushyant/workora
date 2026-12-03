using AutoMapper;
using MediatR;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Roles.Commands;
using Workora.Application.Features.Roles.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Roles.Handlers;

/// <summary>
/// Handler for <see cref="UpdateRoleCommand"/>.
/// </summary>
public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, ApiResponse<RoleDto>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateRoleCommandHandler"/> class.
    /// </summary>
    public UpdateRoleCommandHandler(IRoleRepository roleRepository, IRoleGuard roleGuard, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _roleRepository = roleRepository;
        _roleGuard = roleGuard;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<RoleDto>> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdWithPermissionsAsync(request.Id, cancellationToken);
        if (role == null)
        {
            return ApiResponse<RoleDto>.Fail(ResponseMessage.RoleNotFound.GetDescription());
        }

        _roleGuard.EnsureEditable(role);

        var isUnique = await _roleRepository.IsNameUniqueAsync(request.Name, request.Id, cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<RoleDto>.Fail(ResponseMessage.RoleNameAlreadyExists.GetDescription());
        }

        role.Update(request.Name, request.Description);
        _roleRepository.Update(role);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<RoleDto>(role);
        return ApiResponse<RoleDto>.Success(dto, ResponseMessage.RoleUpdated.GetDescription());
    }
}
