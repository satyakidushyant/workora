using MediatR;
using Workora.Application.Features.Users.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Queries;

/// <summary>
/// Gets the company access grants of a user.
/// </summary>
/// <param name="UserId">The user id.</param>
public record GetUserCompanyAccessQuery(Guid UserId) : IRequest<ApiResponse<List<UserCompanyAccessDto>>>;
