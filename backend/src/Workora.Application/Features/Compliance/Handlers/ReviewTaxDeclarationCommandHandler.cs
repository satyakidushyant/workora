using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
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
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public ReviewTaxDeclarationCommandHandler(ITaxDeclarationRepository declarations, ISelfServiceEmployeeResolver self, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _declarations = declarations;
        _self = self;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(ReviewTaxDeclarationCommand request, CancellationToken cancellationToken)
    {
        var declaration = await _declarations.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<TaxDeclaration>(request.Id, cancellationToken), cancellationToken);
        if (declaration == null)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxDeclarationNotFound);
        }

        if (declaration.Status != TaxDeclarationStatus.Submitted)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxDeclarationNotPendingReview);
        }

        var reviewerId = await _self.CurrentUserIdAsync(cancellationToken);
        declaration.Review(request.Accept, reviewerId, request.Comments);
        _declarations.Update(declaration);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var message = request.Accept ? ComplianceMessages.TaxDeclarationVerified : ComplianceMessages.TaxDeclarationRejected;
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(declaration), message);
    }
}
