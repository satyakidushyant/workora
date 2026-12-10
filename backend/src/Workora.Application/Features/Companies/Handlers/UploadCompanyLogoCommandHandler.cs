using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Commands;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Handlers;

/// <summary>
/// Handler for <see cref="UploadCompanyLogoCommand"/>.
/// </summary>
public class UploadCompanyLogoCommandHandler : IRequestHandler<UploadCompanyLogoCommand, ApiResponse<bool>>
{
    private readonly ICompanyRepository _companyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="UploadCompanyLogoCommandHandler"/> class.
    /// </summary>
    public UploadCompanyLogoCommandHandler(ICompanyRepository companyRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _tenantContext = tenantContext;
        _companyRepository = companyRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(UploadCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        var company = _tenantContext.ResolveCompanyId(request.CompanyId) is int companyId and > 0
            ? await _companyRepository.GetByIdAsync(companyId, cancellationToken)
            : null;

        if (company == null)
        {
            return ApiResponse<bool>.Fail(CompanyMessages.NotFound);
        }

        company.UpdateLogo(request.LogoUrl);
        _companyRepository.Update(company);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, CompanyMessages.Updated);
    }
}
