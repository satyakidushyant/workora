using FluentValidation;
using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Companies.DTOs;
namespace Workora.Application.Features.Companies.Commands.UploadCompanyLogo;

/// <summary>
/// Handler for <see cref="UploadCompanyLogoCommand"/>.
/// </summary>
public class UploadCompanyLogoCommandHandler : IRequestHandler<UploadCompanyLogoCommand, ApiResponse<bool>>
{
    private readonly ICompanyRepository _companyRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="UploadCompanyLogoCommandHandler"/> class.
    /// </summary>
    public UploadCompanyLogoCommandHandler(ICompanyRepository companyRepository, IUnitOfWork unitOfWork)
    {
        _companyRepository = companyRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(UploadCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        var company = request.CompanyId.HasValue
            ? await _companyRepository.GetByIdAsync(request.CompanyId.Value, cancellationToken)
            : await _companyRepository.GetDefaultCompanyAsync(cancellationToken);

        if (company == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.CompanyNotFound.GetDescription());
        }

        company.UpdateLogo(request.LogoUrl);
        _companyRepository.Update(company);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, ResponseMessage.CompanyUpdated.GetDescription());
    }
}
