using System.Security.Cryptography;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.SuperAdmin.Commands;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Handlers;

/// <summary>
/// Handler for <see cref="RegisterOrganizationCommand"/>: provisioning as in MultiTenancy_Architecture.md §9.2.
/// Runs in the platform scope, so every tenant row is stamped explicitly.
/// </summary>
public class RegisterOrganizationCommandHandler : IRequestHandler<RegisterOrganizationCommand, ApiResponse<OrganizationDto>>
{
    /// <summary>How long the owner's set-password invitation stays valid.</summary>
    public static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    private readonly IGenericRepository<Company> _companyRepository;
    private readonly IGenericRepository<Tenant> _tenantRepository;
    private readonly IGenericRepository<SubscriptionPlan> _planRepository;
    private readonly IGenericRepository<TenantSubscription> _subscriptionRepository;
    private readonly IGenericRepository<UserCompanyAccess> _accessRepository;
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPasswordResetTokenRepository _resetTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly ICompanyProvisioner _companyProvisioner;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppLinkBuilder _links;

    /// <summary>
    /// Initializes a new instance of the <see cref="RegisterOrganizationCommandHandler"/> class.
    /// </summary>
    public RegisterOrganizationCommandHandler(
        IGenericRepository<Company> companyRepository,
        IGenericRepository<Tenant> tenantRepository,
        IGenericRepository<SubscriptionPlan> planRepository,
        IGenericRepository<TenantSubscription> subscriptionRepository,
        IGenericRepository<UserCompanyAccess> accessRepository,
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPasswordResetTokenRepository resetTokenRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        ICompanyProvisioner companyProvisioner,
        IUnitOfWork unitOfWork,
        IAppLinkBuilder links)
    {
        _links = links;
        _companyRepository = companyRepository;
        _tenantRepository = tenantRepository;
        _planRepository = planRepository;
        _subscriptionRepository = subscriptionRepository;
        _accessRepository = accessRepository;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _resetTokenRepository = resetTokenRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _companyProvisioner = companyProvisioner;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Provisions the organization in one transaction.
    /// </summary>
    public async Task<ApiResponse<OrganizationDto>> Handle(RegisterOrganizationCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (await _tenantRepository.GetFirstOrDefaultAsync(t => t.Code == code, cancellationToken) != null ||
            await _companyRepository.GetFirstOrDefaultAsync(c => c.Code == code, cancellationToken) != null)
        {
            return ApiResponse<OrganizationDto>.Fail(ResponseMessage.OrganizationCodeAlreadyExists.GetDescription());
        }

        EmailAddress ownerEmail;
        try
        {
            ownerEmail = EmailAddress.Create((string.IsNullOrWhiteSpace(request.OwnerEmail) ? request.Email : request.OwnerEmail)!);
        }
        catch (ArgumentException ex)
        {
            return ApiResponse<OrganizationDto>.Fail(ex.Message);
        }

        if (!await _userRepository.IsEmailUniqueAsync(ownerEmail, cancellationToken))
        {
            return ApiResponse<OrganizationDto>.Fail("A user with the owner's email already exists.");
        }

        var plan = request.PlanId is { } planId
            ? await _planRepository.GetFirstOrDefaultAsync(p => p.Id == planId && p.IsActive, cancellationToken)
            : await _planRepository.GetFirstOrDefaultAsync(p => p.Code == DefaultPlanCode && p.IsActive, cancellationToken)
              ?? await _planRepository.GetFirstOrDefaultAsync(p => p.IsActive && p.IsPublic, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<OrganizationDto>.Fail(ResponseMessage.SubscriptionPlanNotFound.GetDescription());
        }

        var ownerRole = await _roleRepository.GetByNameAsync(CompanyAccessResolver.TenantAdminRole, cancellationToken);
        if (ownerRole == null || ownerRole.TenantId != null)
        {
            return ApiResponse<OrganizationDto>.Fail("The TenantAdmin role is missing. Run the database seeder.");
        }

        // Everything below is one transaction: a failure leaves no half-created organization.
        await _unitOfWork.EnsureTransactionAsync(cancellationToken);

        // 1. Tenant (Provisioning).
        var tenant = Tenant.Create(code, request.Name, request.Email!, request.Phone);
        await _tenantRepository.AddAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 2. Trial subscription.
        var subscription = TenantSubscription.StartTrial(plan, today);
        subscription.AssignTenant(tenant.Id);
        await _subscriptionRepository.AddAsync(subscription, cancellationToken);

        // 3. First company.
        var company = Company.Create(
            request.Name,
            code,
            request.RegistrationNumber,
            request.TaxId,
            request.Email,
            request.Phone,
            request.Website,
            request.FiscalYearStartMonth,
            request.Currency,
            request.Address);
        company.AssignTenant(tenant.Id);
        await _companyRepository.AddAsync(company, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 4. Default masters of the company.
        await _companyProvisioner.SeedAsync(company, tenant.Id, today, tenantIsNew: true, cancellationToken);

        // 5. Owner user: TenantAdmin with the company as default. The password is random and never shown;
        //    the owner sets their own through the invitation link.
        var owner = User.Create(
            ownerEmail,
            string.IsNullOrWhiteSpace(request.OwnerFirstName) ? request.Name.Trim() : request.OwnerFirstName.Trim(),
            string.IsNullOrWhiteSpace(request.OwnerLastName) ? "Admin" : request.OwnerLastName.Trim(),
            _passwordHasher.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));
        owner.AssignTenant(tenant.Id);
        await _userRepository.AddAsync(owner, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _userRepository.AssignUserRolesAsync(owner.Id, new[] { ownerRole.Id }, cancellationToken);

        var access = UserCompanyAccess.Create(owner.Id, company.Id, isDefault: true);
        access.AssignTenant(tenant.Id);
        await _accessRepository.AddAsync(access, cancellationToken);

        // 6. Ready: start the trial.
        tenant.StartTrial();
        _tenantRepository.Update(tenant);

        // 7. Invitation (sent by the PasswordResetRequested event handler after the save).
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var link = _links.SetPassword(rawToken, owner.Email.Value);
        var invitation = PasswordResetToken.Create(
            owner.Id,
            _tokenService.HashToken(rawToken),
            DateTimeOffset.UtcNow.Add(InvitationLifetime),
            owner.Email.Value,
            link);
        invitation.AssignTenant(tenant.Id);
        await _resetTokenRepository.AddAsync(invitation, cancellationToken);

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
            Address = company.Address,
            FiscalYearStartMonth = company.FiscalYearStartMonth,
            Currency = company.Currency,
            SubscriptionPlan = plan.Name,
            Status = tenant.Status.ToString(),
            OwnerEmail = owner.Email.Value,
            IsActive = company.IsActive,
            CreatedAt = company.CreatedAt
        };

        return ApiResponse<OrganizationDto>.Success(dto, ResponseMessage.OrganizationRegistered.GetDescription());
    }

    /// <summary>The plan used when none is chosen.</summary>
    public const string DefaultPlanCode = "STARTER";
}
