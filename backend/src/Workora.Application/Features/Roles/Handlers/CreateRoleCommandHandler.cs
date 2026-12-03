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
/// Handler for <see cref="CreateRoleCommand"/>.
/// </summary>
public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, ApiResponse<RoleDto>>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IRoleGuard _roleGuard;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateRoleCommandHandler"/> class.
    /// </summary>
    public CreateRoleCommandHandler(
        IRoleRepository roleRepository, IRoleGuard roleGuard,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _roleRepository = roleRepository;
        _roleGuard = roleGuard;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<RoleDto>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var isUnique = await _roleRepository.IsNameUniqueAsync(request.Name, cancellationToken: cancellationToken);
        if (!isUnique)
        {
            return ApiResponse<RoleDto>.Fail(ResponseMessage.RoleNameAlreadyExists.GetDescription());
        }

        await _roleGuard.EnsureAssignableAsync(false, request.PermissionIds ?? Enumerable.Empty<int>(), cancellationToken);

        var role = Role.Create(request.Name, request.Description);
        await _roleRepository.AddAsync(role, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (request.PermissionIds != null && request.PermissionIds.Any())
        {
            await _roleRepository.SetRolePermissionsAsync(role.Id, request.PermissionIds, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var createdRole = await _roleRepository.GetByIdWithPermissionsAsync(role.Id, cancellationToken) ?? role;
        var dto = _mapper.Map<RoleDto>(createdRole);
        return ApiResponse<RoleDto>.Success(dto, ResponseMessage.RoleCreated.GetDescription());
    }
}
