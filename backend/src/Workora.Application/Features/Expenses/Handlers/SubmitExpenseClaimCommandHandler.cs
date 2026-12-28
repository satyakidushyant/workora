using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Handlers;

/// <summary>Handler for <see cref="SubmitExpenseClaimCommand"/>.</summary>
public class SubmitExpenseClaimCommandHandler : IRequestHandler<SubmitExpenseClaimCommand, ApiResponse<ExpenseClaimDto>>
{
    private readonly IExpenseClaimRepository _claims;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IFileStorageService _storage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanySettings _settings;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public SubmitExpenseClaimCommandHandler(IExpenseClaimRepository claims, ISelfServiceEmployeeResolver self, IFileStorageService storage, IUnitOfWork unitOfWork,
        ICompanySettings settings, IEntityIdResolver ids)
    {
        _ids = ids;
        _settings = settings;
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
            return ApiResponse<ExpenseClaimDto>.Fail(error!);
        }

        if (request.ExpenseDate < employee.HireDate)
        {
            return ApiResponse<ExpenseClaimDto>.Fail(ExpenseMessages.CheckDate,
                new List<FieldError> { new("expenseDate", ExpenseMessages.ExpenseIsFromBeforeYouJoined) });
        }

        // The largest claim is the company's setting.
        var maxClaim = await _settings.GetAsync(employee.CompanyId, CompanySettingCatalog.ExpenseMaxClaim, cancellationToken);
        if (request.Amount > maxClaim)
        {
            var message = string.Format(ExpenseMessages.SingleClaimCanBeAtMostFormat, CompanySettingCatalog.Amount(maxClaim));
            return ApiResponse<ExpenseClaimDto>.Fail(message, new List<FieldError> { new("amount", message) });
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
        return ApiResponse<ExpenseClaimDto>.Success(await ExpenseClaimDto.FromAsync(saved!, null, _ids, cancellationToken), ExpenseMessages.ClaimSubmitted);
    }
}
