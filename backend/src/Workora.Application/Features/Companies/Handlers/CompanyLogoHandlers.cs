using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.Common;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.Companies.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Companies.Handlers;

/// <summary>
/// The active company's logo: upload (checked to be a PNG or JPEG that payslip PDFs can draw), remove and download.
/// </summary>
public class CompanyLogoHandlers :
    IRequestHandler<SetCompanyLogoCommand, ApiResponse<CompanyDto>>,
    IRequestHandler<RemoveCompanyLogoCommand, ApiResponse<CompanyDto>>,
    IRequestHandler<GetCompanyLogoQuery, ApiResponse<CompanyLogoFile>>
{
    private readonly ICompanyRepository _companies;
    private readonly ITenantContext _tenantContext;
    private readonly IFileStorageService _storage;
    private readonly ICompanyLogoStore _logos;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    /// <summary>Initializes a new instance.</summary>
    public CompanyLogoHandlers(ICompanyRepository companies, ITenantContext tenantContext, IFileStorageService storage, ICompanyLogoStore logos,
        IUnitOfWork unitOfWork, IMapper mapper)
    {
        _companies = companies;
        _tenantContext = tenantContext;
        _storage = storage;
        _logos = logos;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanyDto>> Handle(SetCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        var company = await ActiveCompanyAsync(cancellationToken);
        if (company == null) return ApiResponse<CompanyDto>.Fail(CompanyMessages.NotFound);
        if (request.File is not { Length: > 0 } file) return ApiResponse<CompanyDto>.Fail(CompanyMessages.LogoMissing);
        if (file.Length > CompanyLimits.MaxLogoBytes) return ApiResponse<CompanyDto>.Fail(CompanyMessages.LogoTooLarge);

        using var buffer = new MemoryStream();
        await file.Content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length > CompanyLimits.MaxLogoBytes) return ApiResponse<CompanyDto>.Fail(CompanyMessages.LogoTooLarge);
        var logo = CompanyLogo.From(buffer.ToArray());
        if (logo?.Image == null) return ApiResponse<CompanyDto>.Fail(CompanyMessages.LogoUnsupported);

        buffer.Position = 0;
        var name = logo.ContentType == "image/png" ? "logo.png" : "logo.jpg";
        var key = await _storage.UploadAsync(buffer, name, CompanyLimits.LogoStorageModule, cancellationToken);
        var old = company.LogoFileKey;
        company.SetLogoFile(key);
        _companies.Update(company);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (old != null) await _storage.DeleteAsync(old, cancellationToken);
        return ApiResponse<CompanyDto>.Success(_mapper.Map<CompanyDto>(company), CompanyMessages.LogoSaved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanyDto>> Handle(RemoveCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        var company = await ActiveCompanyAsync(cancellationToken);
        if (company == null) return ApiResponse<CompanyDto>.Fail(CompanyMessages.NotFound);
        if (company.LogoFileKey is not { } old) return ApiResponse<CompanyDto>.Fail(CompanyMessages.NoLogo);
        company.SetLogoFile(null);
        _companies.Update(company);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _storage.DeleteAsync(old, cancellationToken);
        return ApiResponse<CompanyDto>.Success(_mapper.Map<CompanyDto>(company), CompanyMessages.LogoRemoved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CompanyLogoFile>> Handle(GetCompanyLogoQuery request, CancellationToken cancellationToken)
    {
        var company = await ActiveCompanyAsync(cancellationToken);
        var logo = company == null ? null : await _logos.LoadAsync(company.LogoFileKey, cancellationToken);
        return logo == null
            ? ApiResponse<CompanyLogoFile>.Fail(CompanyMessages.NoLogo)
            : ApiResponse<CompanyLogoFile>.Success(new CompanyLogoFile(new MemoryStream(logo.Bytes),
                logo.ContentType == "image/png" ? "logo.png" : "logo.jpg", logo.ContentType));
    }

    private async Task<Company?> ActiveCompanyAsync(CancellationToken cancellationToken) =>
        _tenantContext.ResolveCompanyId() is int id and > 0 ? await _companies.GetByIdAsync(id, cancellationToken) : null;
}
