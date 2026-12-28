using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Notifications.Common;
using Workora.Domain.Entities;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

/// <summary>
/// Handler for <see cref="ReopenTaxDeclarationCommand"/>. The employee is told; nobody reopens their own.
/// </summary>
public class ReopenTaxDeclarationCommandHandler : IRequestHandler<ReopenTaxDeclarationCommand, ApiResponse<TaxDeclarationDto>>
{
    private readonly ITaxDeclarationRepository _declarations;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public ReopenTaxDeclarationCommandHandler(ITaxDeclarationRepository declarations, ISelfServiceEmployeeResolver self, INotifier notifier,
        IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _declarations = declarations;
        _self = self;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TaxDeclarationDto>> Handle(ReopenTaxDeclarationCommand request, CancellationToken cancellationToken)
    {
        var declaration = await _declarations.GetWithEmployeeAsync(await _ids.IdOrNoMatchAsync<TaxDeclaration>(request.Id, cancellationToken), cancellationToken);
        if (declaration == null) return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxDeclarationNotFound);
        if (declaration.Employee.UserId == await _self.CurrentUserIdAsync(cancellationToken))
        {
            return ApiResponse<TaxDeclarationDto>.Fail(ComplianceMessages.TaxDeclarationOwnNotAllowed);
        }

        try
        {
            declaration.Reopen();
        }
        catch (DomainException e)
        {
            return ApiResponse<TaxDeclarationDto>.Fail(e.Message);
        }

        await _notifier.NotifyAsync(NotificationRecipients.Employees(declaration.EmployeeId),
            NotificationTexts.TaxDeclarationReopened(declaration.FinancialYearStart), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<TaxDeclarationDto>.Success(TaxDeclarationMapper.ToDto(declaration), ComplianceMessages.TaxDeclarationReopened);
    }
}
