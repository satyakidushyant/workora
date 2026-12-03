using AutoMapper;
using MediatR;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Roles.Commands;
using Workora.Application.Features.Roles.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Roles.Handlers;

/// <summary>
/// Handler for <see cref="CloneRoleCommand"/>.
/// </summary>
public class CloneRoleCommandHandler : IRequestHandler<CloneRoleCommand, ApiResponse<RoleDto>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CloneRoleCommandHandler"/> class.
    /// </summary>
    public CloneRoleCommandHandler(IRoleRepository roleRepository, IRoleGuard roleGuard, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _roleRepository = roleRepository;
        _roleGuard = roleGuard;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<RoleDto>> Handle(CloneRoleCommand request, CancellationToken cancellationToken)
    {
        var sourceRole = await _roleRepository.GetByIdWithPermissionsAsync(request.SourceRoleId, cancellationToken);
        if (sourceRole == null)
        {
            return ApiResponse<RoleDto>.Fail(ResponseMessage.RoleNotFound.GetDescription());
        }

        var isUnique = await _roleRepository.IsNameUniqueAsync(request.NewName, cancellationToken: cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<RoleDto>.Fail(ResponseMessage.RoleNameAlreadyExists.GetDescription());
        }

        // A clone is a normal role, so it may not carry platform permissions (e.g. when cloning a platform role).
        await _roleGuard.EnsureAssignableAsync(false, sourceRole.RolePermissions.Select(rp => rp.PermissionId), cancellationToken);

        var description = request.Description ?? $"Cloned from {sourceRole.Name}";
        var newRole = Role.Create(request.NewName, description);

        await _roleRepository.AddAsync(newRole, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (sourceRole.RolePermissions.Any())
        {
            var permissionIds = sourceRole.RolePermissions.Select(rp => rp.PermissionId).ToList();
            await _roleRepository.SetRolePermissionsAsync(newRole.Id, permissionIds, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var resultRole = await _roleRepository.GetByIdWithPermissionsAsync(newRole.Id, cancellationToken) ?? newRole;
        var dto = _mapper.Map<RoleDto>(resultRole);
        return ApiResponse<RoleDto>.Success(dto, ResponseMessage.RoleCreated.GetDescription());
    }
}
