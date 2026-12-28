using MediatR;
using Workora.Application.Features.Exits.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Exits.Queries;

/// <summary>The active company's exits, newest first.</summary>
public sealed record GetExitsQuery(ExitStatus? Status = null) : IRequest<ApiResponse<ExitListDto>>;

/// <summary>One exit of the active company.</summary>
public sealed record GetExitQuery(Guid Id) : IRequest<ApiResponse<ExitDto>>;

/// <summary>The employees HR may start an exit for.</summary>
public sealed record GetExitCandidatesQuery : IRequest<ApiResponse<IReadOnlyList<ExitCandidateDto>>>;

/// <summary>The signed-in employee's latest exit.</summary>
public sealed record GetMyExitQuery : IRequest<ApiResponse<MyExitDto>>;
