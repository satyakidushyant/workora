using FluentValidation;
using MediatR;
using Workora.Application.Features.Users.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Commands;

/// <summary>
/// Sets the companies a tenant user may work in and their default company.
/// </summary>
/// <param name="UserId">The user id (route).</param>
/// <param name="CompanyUuids">Every company the user may use.</param>
/// <param name="DefaultCompanyUuid">The company the user starts in; must be in <paramref name="CompanyUuids"/>.</param>
public record SetUserCompanyAccessCommand(int UserId, List<Guid> CompanyUuids, Guid DefaultCompanyUuid)
    : IRequest<ApiResponse<List<UserCompanyAccessDto>>>;
