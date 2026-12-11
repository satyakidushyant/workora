using MediatR;
using Workora.Application.Features.Dashboard.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Dashboard.Queries;

/// <summary>The employee dashboard's people widgets for the signed-in user: birthdays, anniversaries, holidays, who is out, own leave and announcements.</summary>
public sealed record GetMyPeopleQuery : IRequest<ApiResponse<MyPeopleDto>>;
