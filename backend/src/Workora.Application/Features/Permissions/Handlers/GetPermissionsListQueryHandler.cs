using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Permissions.DTOs;
using Workora.Application.Features.Permissions.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Permissions.Handlers;

/// <summary>
/// Handler for <see cref="GetPermissionsListQuery"/>.
/// </summary>
public class GetPermissionsListQueryHandler : IRequestHandler<GetPermissionsListQuery, ApiResponse<IReadOnlyList<ModulePermissionsDto>>>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IMapper _mapper;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetPermissionsListQueryHandler"/> class.
    /// </summary>
    public GetPermissionsListQueryHandler(IPermissionRepository permissionRepository, IMapper mapper, ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
        _permissionRepository = permissionRepository;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ModulePermissionsDto>>> Handle(GetPermissionsListQuery request, CancellationToken cancellationToken)
    {
        var permissions = await _permissionRepository.GetAllAsync(cancellationToken);

        // Tenant users build roles from tenant permissions only; platform permissions are never assignable to them.
        if (_tenantContext.HasTenant)
        {
            permissions = permissions.Where(p => !RoleGuard.IsPlatformPermission(p.Code)).ToList();
        }
        var permissionDtos = _mapper.Map<IReadOnlyList<PermissionDto>>(permissions);

        var grouped = permissionDtos
            .GroupBy(p => p.Module)
            .Select(g => new ModulePermissionsDto
            {
                Module = g.Key,
                Permissions = g.ToList()
            })
            .OrderBy(m => m.Module)
            .ToList();

        return ApiResponse<IReadOnlyList<ModulePermissionsDto>>.Success(grouped);
    }
}
