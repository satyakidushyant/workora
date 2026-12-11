using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Compliance.Common;
using Workora.Application.Features.Compliance.DTOs;
using Workora.Application.Features.Compliance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Compliance.Handlers;

/// <summary>
/// Handler for <see cref="GetStatutoryReportQuery"/>.
/// </summary>
public class GetStatutoryReportQueryHandler : IRequestHandler<GetStatutoryReportQuery, ApiResponse<StatutoryReportDto>>
{
    private readonly IPayrollRepository _payrollRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the handler.
    /// </summary>
    public GetStatutoryReportQueryHandler(IPayrollRepository payrollRepository, ITenantContext tenantContext, IEntityIdResolver ids)
    {
        _ids = ids;
        _payrollRepository = payrollRepository;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<StatutoryReportDto>> Handle(GetStatutoryReportQuery request, CancellationToken cancellationToken)
    {
        var companyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        var runs = await _payrollRepository.GetForStatutoryAsync(companyId, request.Month, request.Year, cancellationToken);
        return ApiResponse<StatutoryReportDto>.Success(StatutoryRules.BuildReport(request.Month, request.Year, runs));
    }
}
