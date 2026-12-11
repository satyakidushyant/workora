using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Branches.DTOs;
using Workora.Application.Features.Branches.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Branches.Handlers;

/// <summary>
/// Handler for <see cref="GetBranchesListQuery"/>.
/// </summary>
public class GetBranchesListQueryHandler : IRequestHandler<GetBranchesListQuery, ApiResponse<PagedResponse<BranchDto>>>
{
    private readonly IBranchRepository _branchRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetBranchesListQueryHandler"/> class.
    /// </summary>
    public GetBranchesListQueryHandler(
        IBranchRepository branchRepository,
        ITenantContext tenantContext,
        IEntityIdResolver ids)
    {
        _branchRepository = branchRepository;
        _tenantContext = tenantContext;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<BranchDto>>> Handle(GetBranchesListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(await _ids.FilterIdAsync<Company>(request.CompanyId, cancellationToken));

        var branches = await _branchRepository.GetPagedListAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            request.IsActive,
            targetCompanyId,
            cancellationToken);

        var totalCount = await _branchRepository.GetCountAsync(
            request.SearchTerm,
            request.IsActive,
            targetCompanyId,
            cancellationToken);

        var dtos = branches.Select(BranchDto.From).ToList();
        var paged = new PagedResponse<BranchDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<BranchDto>>.Success(paged);
    }
}
