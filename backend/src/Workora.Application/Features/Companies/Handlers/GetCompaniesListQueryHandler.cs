using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.Companies.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Handlers;

/// <summary>
/// Handler for <see cref="GetCompaniesListQuery"/>.
/// Returns all companies for SuperAdmin users, or strictly the tenant company for tenant users.
/// </summary>
public class GetCompaniesListQueryHandler : IRequestHandler<GetCompaniesListQuery, ApiResponse<IReadOnlyList<CompanyDto>>>
{
    private readonly ICompanyRepository _companyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetCompaniesListQueryHandler"/> class.
    /// </summary>
    public GetCompaniesListQueryHandler(
        ICompanyRepository companyRepository,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService,
        IMapper mapper)
    {
        _companyRepository = companyRepository;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<CompanyDto>>> Handle(GetCompaniesListQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<Company> companies;
        if (_tenantContext.HasTenant && !_tenantContext.BypassTenantFilter)
        {
            // Owners (and support) see every company of the organization, deactivated ones included; others their allowed companies.
            var all = await _companyRepository.GetAllCompaniesAsync(cancellationToken);
            companies = TenantAdminGuard.CallerIsOwner(_currentUserService, _tenantContext)
                ? all
                : all.Where(c => c.IsActive && _tenantContext.AllowedCompanyIds.Contains(c.Id)).ToList();
        }
        else if (_currentUserService.IsInRole(RoleNames.SuperAdmin))
        {
            companies = await _companyRepository.GetAllCompaniesAsync(cancellationToken);
        }
        else
        {
            companies = new List<Company>();
        }

        var dtos = _mapper.Map<IReadOnlyList<CompanyDto>>(companies);
        return ApiResponse<IReadOnlyList<CompanyDto>>.Success(dtos);
    }
}
