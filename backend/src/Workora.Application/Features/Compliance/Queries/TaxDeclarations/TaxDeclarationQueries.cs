using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Queries.TaxDeclarations;

/// <summary>
/// Gets the signed-in employee's declaration for a tax year (the current one by default).
/// </summary>
public record GetMyTaxDeclarationQuery(int? FinancialYear) : IRequest<ApiResponse<MyTaxDeclarationDto>>;

/// <summary>
/// Lists a company's declarations for a tax year.
/// </summary>
public record GetTaxDeclarationsListQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<TaxDeclarationDto>>>
{
    /// <summary>Company to list (defaults to the active company).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Tax year by its starting year (defaults to the current one).</summary>
    public int? FinancialYear { get; init; }

    /// <summary>Optional status filter.</summary>
    public TaxDeclarationStatus? Status { get; init; }
}

/// <summary>
/// Handler for <see cref="GetMyTaxDeclarationQuery"/>.
/// </summary>
public class GetMyTaxDeclarationQueryHandler : IRequestHandler<GetMyTaxDeclarationQuery, ApiResponse<MyTaxDeclarationDto>>
{
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public GetMyTaxDeclarationQueryHandler(ITaxDeclarationRepository declarations, ISelfServiceEmployeeResolver self, IDateTimeProvider clock)
    {
        _declarations = declarations;
        _self = self;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyTaxDeclarationDto>> Handle(GetMyTaxDeclarationQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<MyTaxDeclarationDto>.Fail(error!.Value.GetDescription());
        }

        var current = TaxYear.Current(_clock.UtcNow);
        var year = request.FinancialYear ?? current;
        var declaration = await _declarations.GetForEmployeeAsync(employee.Id, year, cancellationToken);
        var inWindow = year >= current && year <= current + 1;
        var canEdit = inWindow && declaration?.Status != TaxDeclarationStatus.Verified;
        return ApiResponse<MyTaxDeclarationDto>.Success(new MyTaxDeclarationDto(
            year, canEdit, declaration == null ? null : TaxDeclarationMapper.ToDto(declaration)));
    }
}

/// <summary>
/// Handler for <see cref="GetTaxDeclarationsListQuery"/>.
/// </summary>
public class GetTaxDeclarationsListQueryHandler : IRequestHandler<GetTaxDeclarationsListQuery, ApiResponse<PagedResponse<TaxDeclarationDto>>>
{
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public GetTaxDeclarationsListQueryHandler(ITaxDeclarationRepository declarations, ITenantContext tenantContext, IDateTimeProvider clock)
    {
        _declarations = declarations;
        _tenantContext = tenantContext;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<TaxDeclarationDto>>> Handle(GetTaxDeclarationsListQuery request, CancellationToken cancellationToken)
    {
        var companyId = _tenantContext.ResolveCompanyId(request.CompanyId) ?? -1;
        var year = request.FinancialYear ?? TaxYear.Current(_clock.UtcNow);
        var (items, total) = await _declarations.GetPagedAsync(companyId, year, request.Status, request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        var dtos = items.Select(TaxDeclarationMapper.ToDto).ToList();
        return ApiResponse<PagedResponse<TaxDeclarationDto>>.Success(
            new PagedResponse<TaxDeclarationDto>(dtos, total, request.PageNumber, request.PageSize));
    }
}
