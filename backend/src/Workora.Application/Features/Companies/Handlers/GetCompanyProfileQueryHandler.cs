using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.Companies.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Handlers;

/// <summary>
/// Handler for <see cref="GetCompanyProfileQuery"/>.
/// </summary>
public class GetCompanyProfileQueryHandler : IRequestHandler<GetCompanyProfileQuery, ApiResponse<CompanyDto>>
{
    private readonly ICompanyRepository _companyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetCompanyProfileQueryHandler"/> class.
    /// </summary>
    public GetCompanyProfileQueryHandler(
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
    public async Task<ApiResponse<CompanyDto>> Handle(GetCompanyProfileQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);

        Domain.Entities.Company? company = null;
        if (targetCompanyId.HasValue && targetCompanyId.Value > 0)
        {
            company = await _companyRepository.GetByIdAsync(targetCompanyId.Value, cancellationToken);
        }
        else if (_currentUserService.IsInRole(RoleNames.SuperAdmin))
        {
            company = await _companyRepository.GetDefaultCompanyAsync(cancellationToken);
        }

        if (company == null)
        {
            return ApiResponse<CompanyDto>.Fail(CompanyMessages.NotFound);
        }

        var dto = _mapper.Map<CompanyDto>(company);
        return ApiResponse<CompanyDto>.Success(dto);
    }
}
