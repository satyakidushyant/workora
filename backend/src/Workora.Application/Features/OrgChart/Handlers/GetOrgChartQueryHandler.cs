using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.OrgChart.Common;
using Workora.Application.Features.OrgChart.DTOs;
using Workora.Application.Features.OrgChart.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.OrgChart.Handlers;

/// <summary>Handles <see cref="GetOrgChartQuery"/>.</summary>
public sealed class GetOrgChartQueryHandler : IRequestHandler<GetOrgChartQuery, ApiResponse<OrgChartDto>>
{
    private readonly IOrgChartReader _reader;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="GetOrgChartQueryHandler"/> class.</summary>
    /// <param name="reader">Reads the chart.</param>
    /// <param name="tenant">The tenant and companies of the caller.</param>
    /// <param name="currentUser">The caller.</param>
    public GetOrgChartQueryHandler(IOrgChartReader reader, ITenantContext tenant, ICurrentUserService currentUser)
    {
        _reader = reader;
        _tenant = tenant;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OrgChartDto>> Handle(GetOrgChartQuery request, CancellationToken cancellationToken)
    {
        var isAdmin = _currentUser.IsInRole(RoleNames.TenantAdmin);
        var canSeeAll = isAdmin && _tenant.AllowedCompanyIds.Count > 1;
        if (request.AllCompanies && !isAdmin) return ApiResponse<OrgChartDto>.Fail(OrgChartMessages.AllCompaniesAdminOnly);

        IReadOnlyCollection<int> companyIds;
        if (request.AllCompanies)
        {
            companyIds = _tenant.AllowedCompanyIds;
        }
        else if (_tenant.ResolveCompanyId() is int active and > 0)
        {
            companyIds = new[] { active };
        }
        else
        {
            return ApiResponse<OrgChartDto>.Fail(OrgChartMessages.NoCompany);
        }

        var companies = await _reader.CompaniesAsync(companyIds, cancellationToken);
        var people = await _reader.PeopleAsync(companyIds, cancellationToken);
        var departments = await _reader.DepartmentsAsync(companyIds, cancellationToken);
        return ApiResponse<OrgChartDto>.Success(OrgChartBuilder.Build(companies, people, departments, request.AllCompanies, canSeeAll));
    }
}
