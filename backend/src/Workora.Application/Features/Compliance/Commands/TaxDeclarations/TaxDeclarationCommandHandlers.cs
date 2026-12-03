using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Commands.TaxDeclarations;

/// <summary>
/// Handler for <see cref="SubmitMyTaxDeclarationCommand"/>.
/// </summary>
public class SubmitMyTaxDeclarationCommandHandler : IRequestHandler<SubmitMyTaxDeclarationCommand, ApiResponse<TaxDeclarationDto>>
{
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public SubmitMyTaxDeclarationCommandHandler(
        ITaxDeclarationRepository declarations,
        ISelfServiceEmployeeResolver self,
        IDateTimeProvider clock,
        IUnitOfWork unitOfWork)
    {
        _declarations = declarations;
        _self = self;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(SubmitMyTaxDeclarationCommand request, CancellationToken cancellationToken)
    {
        var current = TaxYear.Current(_clock.UtcNow);
        if (request.FinancialYearStart < current || request.FinancialYearStart > current + 1)
        {
            return ApiResponse<TaxDeclarationDto>.Fail("Choose a financial year.",
                new List<FieldError> { new("financialYearStart", "You can declare for this financial year or the next one.") });
        }

        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(error!.Value.GetDescription());
        }

        // The new regime does not allow these deductions, so nothing is kept for it.
        var oldRegime = request.Regime == TaxRegime.Old;
        var c80 = oldRegime ? request.Section80C : 0m;
        var d80 = oldRegime ? request.Section80D : 0m;
        var rent = oldRegime ? request.RentPaidAnnual : 0m;
        var homeLoan = oldRegime ? request.HomeLoanInterest : 0m;
        var other = oldRegime ? request.OtherDeductions : 0m;

        var declaration = await _declarations.GetForEmployeeAsync(employee.Id, request.FinancialYearStart, cancellationToken);
        if (declaration == null)
        {
            declaration = TaxDeclaration.Create(employee.CompanyId, employee.Id, request.FinancialYearStart,
                request.Regime, c80, d80, rent, homeLoan, other);
            await _declarations.AddAsync(declaration, cancellationToken);
        }
        else
        {
            if (declaration.Status == TaxDeclarationStatus.Verified)
            {
                return ApiResponse<TaxDeclarationDto>.Fail(ResponseMessage.TaxDeclarationLocked.GetDescription());
            }

            declaration.Submit(request.Regime, c80, d80, rent, homeLoan, other);
            _declarations.Update(declaration);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _declarations.GetForEmployeeAsync(employee.Id, request.FinancialYearStart, cancellationToken);
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(saved!), ResponseMessage.TaxDeclarationSubmitted.GetDescription());
    }
}

/// <summary>
/// Handler for <see cref="ReviewTaxDeclarationCommand"/>.
/// </summary>
public class ReviewTaxDeclarationCommandHandler : IRequestHandler<ReviewTaxDeclarationCommand, ApiResponse<TaxDeclarationDto>>
{
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public ReviewTaxDeclarationCommandHandler(ITaxDeclarationRepository declarations, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork)
    {
        _declarations = declarations;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(ReviewTaxDeclarationCommand request, CancellationToken cancellationToken)
    {
        var declaration = await _declarations.GetWithEmployeeAsync(request.Id, cancellationToken);
        if (declaration == null)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(ResponseMessage.TaxDeclarationNotFound.GetDescription());
        }

        if (declaration.Status != TaxDeclarationStatus.Submitted)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(ResponseMessage.TaxDeclarationNotPendingReview.GetDescription());
        }

        var reviewerId = await _self.CurrentUserIdAsync(cancellationToken);
        declaration.Review(request.Accept, reviewerId, request.Comments);
        _declarations.Update(declaration);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var message = request.Accept ? ResponseMessage.TaxDeclarationVerified : ResponseMessage.TaxDeclarationRejected;
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(declaration), message.GetDescription());
    }
}
