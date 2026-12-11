using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

/// <summary>
/// Handler for <see cref="GetTaxDeclarationsListQuery"/>.
/// </summary>
public class GetTaxDeclarationsListQueryHandler : IRequestHandler<GetTaxDeclarationsListQuery, ApiResponse<PagedResponse<TaxDeclarationDto>>>
{
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _clock;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public GetTaxDeclarationsListQueryHandler(ITaxDeclarationRepository declarations, ITenantContext tenantContext, IDateTimeProvider clock, IEntityIdResolver ids)
    {
        _ids = ids;
        _declarations = declarations;
        _tenantContext = tenantContext;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<TaxDeclarationDto>>> Handle(GetTaxDeclarationsListQuery request, CancellationToken cancellationToken)
    {
        var companyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        var year = request.FinancialYear ?? TaxYear.Current(_clock.UtcNow);
        var (items, total) = await _declarations.GetPagedAsync(companyId, year, request.Status, request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        var dtos = items.Select(TaxDeclarationMapper.ToDto).ToList();
        return ApiResponse<PagedResponse<TaxDeclarationDto>>.Success(
            new PagedResponse<TaxDeclarationDto>(dtos, total, request.PageNumber, request.PageSize));
    }
}
