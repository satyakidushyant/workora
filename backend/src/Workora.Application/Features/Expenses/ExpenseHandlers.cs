using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses;

/// <summary>
/// Works out the signed-in user as an expense reviewer.
/// </summary>
public sealed class ExpenseReviewerResolver : IExpenseReviewerResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="ExpenseReviewerResolver"/> class.</summary>
    public ExpenseReviewerResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser)
    {
        _self = self;
        _currentUser = currentUser;
    }

    /// <summary>The signed-in user as a reviewer.</summary>
    public async Task<ExpenseReviewer> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        return new ExpenseReviewer(
            employee?.Id,
            _currentUser.HasPermission("expenses.finance"),
            _currentUser.HasPermission("expenses.approve"));
    }
}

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

    /// <summary>Initializes a new instance of the handler.</summary>
    public ExpenseQueryHandlers(IExpenseClaimRepository claims, IExpenseReviewerResolver reviewers, ISelfServiceEmployeeResolver self,
        ITenantContext tenant, IFileStorageService storage)
    {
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
        var companyId = _tenant.ResolveCompanyId(request.CompanyId) ?? -1;
        if (!reviewer.IsFinance && reviewer.EmployeeId == null)
        {
            return ApiResponse<PagedResponse<ExpenseClaimDto>>.Success(
                new PagedResponse<ExpenseClaimDto>(new List<ExpenseClaimDto>(), 0, request.PageNumber, request.PageSize));
        }

        var (items, total) = await _claims.GetPagedAsync(companyId, request.Status, request.Category,
            reviewer.IsFinance ? null : reviewer.EmployeeId, request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<PagedResponse<ExpenseClaimDto>>.Success(new PagedResponse<ExpenseClaimDto>(
            items.Select(c => ExpenseClaimDto.From(c, reviewer)).ToList(), total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExpenseClaimDto>> Handle(GetExpenseClaimByIdQuery request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var claim = await _claims.GetWithEmployeeAsync(request.Id, cancellationToken);
        return claim == null || !reviewer.CanSee(claim)
            ? ApiResponse<ExpenseClaimDto>.Fail(ResponseMessage.ExpenseClaimNotFound.GetDescription())
            : ApiResponse<ExpenseClaimDto>.Success(ExpenseClaimDto.From(claim, reviewer));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ExpenseClaimDto>>> Handle(GetMyExpenseClaimsQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<ExpenseClaimDto>>.Fail(error!.Value.GetDescription());
        }

        var claims = await _claims.GetByEmployeeIdAsync(employee.Id, cancellationToken);
        return ApiResponse<IReadOnlyList<ExpenseClaimDto>>.Success(claims.Select(c => ExpenseClaimDto.From(c, null)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ReceiptFile>> Handle(GetExpenseReceiptQuery request, CancellationToken cancellationToken)
    {
        var claim = await _claims.GetWithEmployeeAsync(request.Id, cancellationToken);
        if (claim == null || !claim.HasReceipt)
        {
            return ApiResponse<ReceiptFile>.Fail(ResponseMessage.ExpenseReceiptNotFound.GetDescription());
        }

        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        if (!reviewer.CanSee(claim))
        {
            return ApiResponse<ReceiptFile>.Fail(ResponseMessage.ExpenseReceiptNotFound.GetDescription());
        }

        var stream = await _storage.OpenReadAsync(claim.ReceiptUrl, cancellationToken);
        return stream == null
            ? ApiResponse<ReceiptFile>.Fail(ResponseMessage.ExpenseReceiptNotFound.GetDescription())
            : ApiResponse<ReceiptFile>.Success(new ReceiptFile(stream, claim.ReceiptFileName ?? "receipt",
                claim.ReceiptContentType ?? "application/octet-stream"));
    }
}

/// <summary>Handler for <see cref="SubmitExpenseClaimCommand"/>.</summary>
public class SubmitExpenseClaimCommandHandler : IRequestHandler<SubmitExpenseClaimCommand, ApiResponse<ExpenseClaimDto>>
{
    private readonly IExpenseClaimRepository _claims;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IFileStorageService _storage;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public SubmitExpenseClaimCommandHandler(IExpenseClaimRepository claims, ISelfServiceEmployeeResolver self, IFileStorageService storage, IUnitOfWork unitOfWork)
    {
        _claims = claims;
        _self = self;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExpenseClaimDto>> Handle(SubmitExpenseClaimCommand request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(error!.Value.GetDescription());
        }

        if (request.ExpenseDate < employee.HireDate)
        {
            return ApiResponse<ExpenseClaimDto>.Fail("Check the date.",
                new List<FieldError> { new("expenseDate", "The expense is from before you joined.") });
        }

        var claim = ExpenseClaim.Create(employee.CompanyId, employee.Id, request.Category, request.ExpenseDate,
            request.Amount, request.MerchantName, request.Description);

        if (request.Receipt != null)
        {
            var extension = Path.GetExtension(request.Receipt.FileName).ToLowerInvariant();
            var storageId = await _storage.UploadAsync(request.Receipt.Content, request.Receipt.FileName, "expense-receipts", cancellationToken);
            claim.AttachReceipt(storageId, Path.GetFileName(request.Receipt.FileName), ExpenseLimits.ReceiptTypes[extension]);
        }

        await _claims.AddAsync(claim, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _claims.GetWithEmployeeAsync(claim.Id, cancellationToken);
        return ApiResponse<ExpenseClaimDto>.Success(ExpenseClaimDto.From(saved!, null), ResponseMessage.ExpenseClaimSubmitted.GetDescription());
    }
}

/// <summary>Handler for <see cref="ReviewExpenseClaimCommand"/>.</summary>
public class ReviewExpenseClaimCommandHandler : IRequestHandler<ReviewExpenseClaimCommand, ApiResponse<ExpenseClaimDto>>
{
    private readonly IExpenseClaimRepository _claims;
    private readonly IExpenseReviewerResolver _reviewers;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Initializes a new instance of the handler.</summary>
    public ReviewExpenseClaimCommandHandler(IExpenseClaimRepository claims, IExpenseReviewerResolver reviewers, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _claims = claims;
        _reviewers = reviewers;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ExpenseClaimDto>> Handle(ReviewExpenseClaimCommand request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var claim = await _claims.GetWithEmployeeAsync(request.Id, cancellationToken);
        if (claim == null || !reviewer.CanSee(claim))
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ResponseMessage.ExpenseClaimNotFound.GetDescription());
        }

        if (claim.EmployeeId == reviewer.EmployeeId)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ResponseMessage.CannotReviewOwnRequest.GetDescription());
        }

        var (managerApprove, financeApprove, reject) = reviewer.ActionsFor(claim);
        var allowed = request.Action switch
        {
            ExpenseReviewAction.ManagerApprove => managerApprove,
            ExpenseReviewAction.FinanceApprove => financeApprove,
            _ => reject
        };
        if (!allowed)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ResponseMessage.ExpenseClaimActionNotAllowed.GetDescription());
        }

        var userId = await _self.CurrentUserIdAsync(cancellationToken);
        switch (request.Action)
        {
            case ExpenseReviewAction.ManagerApprove:
                claim.ApproveByManager(userId);
                break;
            case ExpenseReviewAction.FinanceApprove:
                claim.ApproveByFinance(userId);
                break;
            default:
                claim.Reject(request.Reason!.Trim());
                break;
        }

        _claims.Update(claim);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var message = request.Action == ExpenseReviewAction.Reject ? ResponseMessage.ExpenseClaimRejected : ResponseMessage.ExpenseClaimApproved;
        return ApiResponse<ExpenseClaimDto>.Success(ExpenseClaimDto.From(claim, reviewer), message.GetDescription());
    }
}
