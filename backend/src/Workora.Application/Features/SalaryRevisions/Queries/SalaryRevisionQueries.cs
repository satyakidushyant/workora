using MediatR;
using Workora.Application.Features.SalaryRevisions.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SalaryRevisions.Queries;

/// <summary>The revisions the caller sees (finance and HR: all; a manager: their direct reports' and their own proposals), newest first.</summary>
public sealed record GetSalaryRevisionsQuery(SalaryRevisionStatus? Status = null, Guid? EmployeeId = null) : IRequest<ApiResponse<SalaryRevisionListDto>>;

/// <summary>The employees the caller may propose a revision for, the company's structures and the earliest date allowed.</summary>
public sealed record GetSalaryRevisionOptionsQuery : IRequest<ApiResponse<SalaryRevisionOptionsDto>>;
