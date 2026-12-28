using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Expenses.Common;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Application.Features.Expenses.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Handlers;

/// <summary>Handler for the expense queries.</summary>
public class ExpenseQueryHandlers :
    IRequestHandler<GetExpenseClaimsListQuery, ApiResponse<PagedResponse<ExpenseClaimDto>>>,
    IRequestHandler<GetExpenseClaimByIdQuery, ApiResponse<ExpenseClaimDto>>,
    IRequestHandler<GetMyExpenseClaimsQuery, ApiResponse<IReadOnlyList<ExpenseClaimDto>>>,
    IRequestHandler<GetExpenseReceiptQuery, ApiResponse<ReceiptFile>>
{
    private readonly IExpenseClaimRepository _claims;
    private readonly IExpenseReviewerResolver _reviewers;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IFileStorageService _storage;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ExpenseQueryHandlers(IExpenseClaimRepository claims, IExpenseReviewerResolver reviewers, ISelfServiceEmployeeResolver self,
        ITenantContext tenant, IFileStorageService storage,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _claims = claims;
        _reviewers = reviewers;
        _self = self;
        _tenant = tenant;
        _storage = storage;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<ExpenseClaimDto>>> Handle(GetExpenseClaimsListQuery request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var companyId = await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        if (!reviewer.IsFinance && reviewer.EmployeeId == null)
        {
            return ApiResponse<PagedResponse<ExpenseClaimDto>>.Success(
                new PagedResponse<ExpenseClaimDto>(new List<ExpenseClaimDto>(), 0, request.PageNumber, request.PageSize));
        }

        var (items, total) = await _claims.GetPagedAsync(companyId, request.Status, request.Category,
            reviewer.IsFinance ? null : reviewer.EmployeeId, request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<PagedResponse<ExpenseClaimDto>>.Success(new PagedResponse<ExpenseClaimDto>(
            await ExpenseClaimDto.FromAsync(items, reviewer, _ids, cancellationToken), total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExpenseClaimDto>> Handle(GetExpenseClaimByIdQuery request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var claim = await _claims.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<ExpenseClaim>(request.Id, cancellationToken), cancellationToken);
        return claim == null || !reviewer.CanSee(claim)
            ? ApiResponse<ExpenseClaimDto>.Fail(ExpenseMessages.ClaimNotFound)
            : ApiResponse<ExpenseClaimDto>.Success(await ExpenseClaimDto.FromAsync(claim, reviewer, _ids, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ExpenseClaimDto>>> Handle(GetMyExpenseClaimsQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<ExpenseClaimDto>>.Fail(error!);
        }

        var claims = await _claims.GetByEmployeeIdAsync(employee.Id, cancellationToken);
        return ApiResponse<IReadOnlyList<ExpenseClaimDto>>.Success(await ExpenseClaimDto.FromAsync(claims, null, _ids, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ReceiptFile>> Handle(GetExpenseReceiptQuery request, CancellationToken cancellationToken)
    {
        var claim = await _claims.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<ExpenseClaim>(request.Id, cancellationToken), cancellationToken);
        if (claim == null || !claim.HasReceipt)
        {
            return ApiResponse<ReceiptFile>.Fail(ExpenseMessages.ReceiptNotFound);
        }

        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        if (!reviewer.CanSee(claim))
        {
            return ApiResponse<ReceiptFile>.Fail(ExpenseMessages.ReceiptNotFound);
        }

        var stream = await _storage.OpenReadAsync(claim.ReceiptUrl, cancellationToken);
        return stream == null
            ? ApiResponse<ReceiptFile>.Fail(ExpenseMessages.ReceiptNotFound)
            : ApiResponse<ReceiptFile>.Success(new ReceiptFile(stream, claim.ReceiptFileName ?? "receipt",
                claim.ReceiptContentType ?? ContentTypes.OctetStream));
    }
}
