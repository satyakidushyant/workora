using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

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
