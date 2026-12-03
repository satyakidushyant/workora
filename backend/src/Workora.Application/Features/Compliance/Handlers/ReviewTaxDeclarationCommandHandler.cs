using MediatR;
using Workora.Application.Common;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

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
