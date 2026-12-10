using MediatR;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SuperAdmin.Commands;

/// <summary>A SuperAdmin changes an organization's profile (FR-02.4).</summary>
/// <param name="TenantUuid">The organization; taken from the route.</param>
/// <param name="Name">The name shown in Workora.</param>
/// <param name="LegalName">The registered legal name, if different.</param>
/// <param name="PrimaryEmail">The organization's main contact email.</param>
/// <param name="Phone">The organization's phone number.</param>
/// <param name="CountryCode">A two-letter ISO 3166 country code.</param>
/// <param name="TimeZone">An IANA time zone such as Asia/Kolkata.</param>
public record UpdateOrganizationProfileCommand(
    Guid TenantUuid,
    string Name,
    string? LegalName,
    string PrimaryEmail,
    string? Phone,
    string CountryCode,
    string TimeZone) : IRequest<ApiResponse<TenantProfileDto>>;
