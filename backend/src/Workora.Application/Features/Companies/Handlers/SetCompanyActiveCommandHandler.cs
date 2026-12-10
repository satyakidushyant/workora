using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Handlers;

/// <summary>
/// Deactivates a company only when nobody still works there, it is not the last active one and the caller is not in it;
/// reactivates any deactivated company. A company never moves to another organization.
/// </summary>
public class SetCompanyActiveCommandHandler : IRequestHandler<SetCompanyActiveCommand, ApiResponse<CompanyDto>>
{
    private readonly ICompanyRepository _companies;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantSnapshotProvider _snapshots;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SetCompanyActiveCommandHandler(ICompanyRepository companies, ITenantContext tenantContext, ITenantSnapshotProvider snapshots, IUnitOfWork unitOfWork, IMapper mapper)
    {
        _companies = companies;
        _tenantContext = tenantContext;
        _snapshots = snapshots;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanyDto>> Handle(SetCompanyActiveCommand request, CancellationToken cancellationToken)
    {
        var company = _tenantContext.HasTenant ? await _companies.GetByUuidAsync(request.CompanyUuid, cancellationToken) : null;
        if (company == null || company.TenantId != _tenantContext.TenantId) return ApiResponse<CompanyDto>.Fail(CompanyMessages.NotFound);

        if (request.Active)
        {
            if (company.IsActive) return ApiResponse<CompanyDto>.Fail(CompanyMessages.AlreadyActive);
            company.Activate();
        }
        else
        {
            if (!company.IsActive) return ApiResponse<CompanyDto>.Fail(CompanyMessages.AlreadyInactive);
            if (company.Id == _tenantContext.CompanyId) return ApiResponse<CompanyDto>.Fail(CompanyMessages.SwitchAwayFirst);
            var others = (await _companies.GetAllCompaniesAsync(cancellationToken)).Count(c => c.IsActive && c.Id != company.Id);
            if (others == 0) return ApiResponse<CompanyDto>.Fail(CompanyMessages.LastActiveCompany);
            var staff = await _companies.CountCurrentEmployeesAsync(company.Id, cancellationToken);
            if (staff > 0) return ApiResponse<CompanyDto>.Fail(string.Format(CompanyMessages.HasCurrentEmployeesFormat, company.Name, staff));
            company.Deactivate();
        }

        _companies.Update(company);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (_tenantContext.TenantUuid is { } tenantUuid) await _snapshots.InvalidateAsync(tenantUuid, cancellationToken);
        return ApiResponse<CompanyDto>.Success(_mapper.Map<CompanyDto>(company), request.Active ? CompanyMessages.Reactivated : CompanyMessages.Deactivated);
    }
}
