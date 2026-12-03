using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Users.DTOs;

/// <summary>
/// Request body for <c>PUT /users/{id}/company-access</c>.
/// </summary>
public record SetUserCompanyAccessRequest(List<Guid> CompanyUuids, Guid DefaultCompanyUuid);
