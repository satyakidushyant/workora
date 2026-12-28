using MediatR;
using Workora.Application.Features.CompanyMoves.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.CompanyMoves.Queries;

/// <summary>Where the employee may move, and what stops it.</summary>
public sealed record GetCompanyMoveOptionsQuery(Guid EmployeeId) : IRequest<ApiResponse<CompanyMoveOptionsDto>>;

/// <summary>Every record of the same person across the companies the caller can see, oldest first.</summary>
public sealed record GetEmployeeRecordsQuery(Guid EmployeeId) : IRequest<ApiResponse<IReadOnlyList<EmployeeRecordDto>>>;
