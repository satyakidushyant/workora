using MediatR;
using Workora.Application.Features.SuperAdmin.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands.RegisterOrganization;

/// <summary>
/// Command to register (provision) a new organization: tenant, trial subscription, first company with its
/// default masters, and the owner (TenantAdmin) user who receives a set-password invitation.
/// </summary>
/// <param name="Name">Organization and first company name.</param>
/// <param name="Code">Unique organization code (also the first company's code).</param>
/// <param name="RegistrationNumber">Company registration number.</param>
/// <param name="TaxId">Company tax id (PAN).</param>
/// <param name="Email">Organization contact email.</param>
/// <param name="Phone">Organization phone.</param>
/// <param name="Website">Company website.</param>
/// <param name="FiscalYearStartMonth">Fiscal year start month (default April).</param>
/// <param name="Currency">Company currency (default INR).</param>
/// <param name="Address">Company address.</param>
/// <param name="PlanId">The plan for the trial; the default public plan when omitted.</param>
/// <param name="OwnerEmail">The owner's sign-in email; <paramref name="Email"/> when omitted.</param>
/// <param name="OwnerFirstName">The owner's first name.</param>
/// <param name="OwnerLastName">The owner's last name.</param>
public record RegisterOrganizationCommand(
    string Name,
    string Code,
    string? RegistrationNumber = null,
    string? TaxId = null,
    string? Email = null,
    string? Phone = null,
    string? Website = null,
    int FiscalYearStartMonth = 4,
    string Currency = "INR",
    string? Address = null,
    int? PlanId = null,
    string? OwnerEmail = null,
    string? OwnerFirstName = null,
    string? OwnerLastName = null) : IRequest<ApiResponse<OrganizationDto>>;
