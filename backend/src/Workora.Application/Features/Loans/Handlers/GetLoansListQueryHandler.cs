using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Loans.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Handlers;

/// <summary>Handler for <see cref="GetLoansListQuery"/>.</summary>
public class GetLoansListQueryHandler : IRequestHandler<GetLoansListQuery, ApiResponse<PagedResponse<LoanDto>>>
{
    private readonly ILoanRepository _loans;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public GetLoansListQueryHandler(ILoanRepository loans, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _loans = loans;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<LoanDto>>> Handle(GetLoansListQuery request, CancellationToken cancellationToken)
    {
        var companyId = await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        var (items, total) = await _loans.GetPagedAsync(companyId, request.Status, request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<PagedResponse<LoanDto>>.Success(new PagedResponse<LoanDto>(
            items.Select(l => LoanDto.From(l, false)).ToList(), total, request.PageNumber, request.PageSize));
    }
}
