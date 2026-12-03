using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.Common;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Handlers;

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
