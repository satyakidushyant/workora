using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.DTOs;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Handlers;

/// <summary>
/// Handler for <see cref="UpdateCompanyProfileCommand"/>.
/// </summary>
public class UpdateCompanyProfileCommandHandler : IRequestHandler<UpdateCompanyProfileCommand, ApiResponse<CompanyDto>>
{
    private readonly ICompanyRepository _companyRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateCompanyProfileCommandHandler"/> class.
    /// </summary>
    public UpdateCompanyProfileCommandHandler(
        ICompanyRepository companyRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEntityIdResolver ids)
    {
        _companyRepository = companyRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanyDto>> Handle(UpdateCompanyProfileCommand request, CancellationToken cancellationToken)
    {
        // The active company, or another one the caller may open; never the organization's first company by default.
        var company = _tenantContext.ResolveCompanyId(await _ids.FilterIdAsync<Domain.Entities.Company>(request.CompanyId, cancellationToken)) is int companyId and > 0
            ? await _companyRepository.GetByIdAsync(companyId, cancellationToken)
            : null;

        if (company == null)
        {
            return ApiResponse<CompanyDto>.Fail(CompanyMessages.NotFound);
        }

        request = request.Normalized();
        company.UpdateProfile(
            request.Name.Trim(),
            request.RegistrationNumber,
            request.TaxId,
            request.Email,
            request.Phone,
            request.Website,
            request.FiscalYearStartMonth,
            request.Currency,
            request.Address);
        company.SetStatutoryIds(request.Tan, request.Gstin, request.PfEstablishmentCode, request.EsicEmployerCode, request.PtRegistrationNumber, request.StateCode);
        company.SetTaxSignatory(request.TaxSignatoryName, request.TaxSignatoryDesignation);

        _companyRepository.Update(company);
        _unitOfWork.ExpectVersion(company, request.Version);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.Map<CompanyDto>(company);
        return ApiResponse<CompanyDto>.Success(dto, CompanyMessages.Updated);
    }
}
