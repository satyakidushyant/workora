using FluentValidation;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands.RegisterOrganization;

/// <summary>
/// Handler for <see cref="RegisterOrganizationCommand"/>.
/// Registers a new tenant organization cleanly without auto-provisioning dummy branches or departments.
/// </summary>
public class RegisterOrganizationCommandHandler : IRequestHandler<RegisterOrganizationCommand, ApiResponse<OrganizationDto>>
{
    private readonly IGenericRepository<Company> _companyRepository;
    private readonly IGenericRepository<Tenant> _tenantRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of the <see cref="RegisterOrganizationCommandHandler"/> class.
    /// </summary>
    public RegisterOrganizationCommandHandler(
        IGenericRepository<Company> companyRepository,
        IGenericRepository<Tenant> tenantRepository,
        IUnitOfWork unitOfWork)
    {
        _companyRepository = companyRepository;
        _tenantRepository = tenantRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Executes registration of a new organization.
    /// </summary>
    public async Task<ApiResponse<OrganizationDto>> Handle(RegisterOrganizationCommand request, CancellationToken cancellationToken)
    {
        var existing = await _companyRepository.GetFirstOrDefaultAsync(
            c => c.Code == request.Code.ToUpperInvariant(), cancellationToken);

        if (existing != null)
        {
            return ApiResponse<OrganizationDto>.Fail(ResponseMessage.OrganizationCodeAlreadyExists.GetDescription());
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return ApiResponse<OrganizationDto>.Fail("Email is required to register an organization.");
        }

        var tenantCode = request.Code.Trim().ToUpperInvariant();
        var existingTenant = await _tenantRepository.GetFirstOrDefaultAsync(t => t.Code == tenantCode, cancellationToken);
        if (existingTenant != null)
        {
            return ApiResponse<OrganizationDto>.Fail(ResponseMessage.OrganizationCodeAlreadyExists.GetDescription());
        }

        // Each registered organization is a new tenant that owns its first company (legal entity).
        var tenant = Tenant.Create(tenantCode, request.Name, request.Email, request.Phone);
        await _tenantRepository.AddAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var company = Company.Create(
            request.Name,
            request.Code,
            request.RegistrationNumber,
            request.TaxId,
            request.Email,
            request.Phone,
            request.Website,
            request.FiscalYearStartMonth,
            request.Currency,
            request.Address);

        company.AssignTenant(tenant.Id);
        tenant.StartTrial();

        await _companyRepository.AddAsync(company, cancellationToken);
        _tenantRepository.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new OrganizationDto
        {
            Id = company.Id,
            TenantUuid = tenant.Uuid,
            Name = company.Name,
            Code = company.Code,
            RegistrationNumber = company.RegistrationNumber,
            TaxId = company.TaxId,
            Email = company.Email,
            Phone = company.Phone,
            Website = company.Website,
            LogoUrl = company.LogoUrl,
            Currency = company.Currency,
            IsActive = company.IsActive,
            CreatedAt = company.CreatedAt
        };

        return ApiResponse<OrganizationDto>.Success(dto, ResponseMessage.OrganizationRegistered.GetDescription());
    }
}
