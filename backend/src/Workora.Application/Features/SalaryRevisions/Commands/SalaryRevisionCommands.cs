using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.SalaryRevisions.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.SalaryRevisions.Commands;

/// <summary>Proposes a change to an employee's monthly basic from a date; <c>NewStructureId</c> moves them to another structure too.</summary>
public sealed record ProposeSalaryRevisionCommand(Guid EmployeeId, SalaryRevisionKind Kind, decimal Value, DateOnly EffectiveFrom, string? Reason,
    Guid? NewStructureId = null) : IRequest<ApiResponse<SalaryRevisionDto>>;

/// <summary>HR sends a revision to finance, with an optional note.</summary>
public sealed record ForwardSalaryRevisionCommand(Guid Id, string? Note) : IRequest<ApiResponse<SalaryRevisionDto>>;

/// <summary>
/// Finance approves a revision, which puts the new salary in place from its date. It holds the payroll lock: a month approved at the
/// same moment would be paid at the old salary with no arrears owed.
/// </summary>
public sealed record ApproveSalaryRevisionCommand(Guid Id, string? Note) : IRequest<ApiResponse<SalaryRevisionDto>>, IPayrollCompanyCommand
{
    /// <inheritdoc />
    Guid? IPayrollCompanyCommand.LockedCompanyId => null;
}

/// <summary>HR or finance rejects a revision with a reason.</summary>
public sealed record RejectSalaryRevisionCommand(Guid Id, string? Reason) : IRequest<ApiResponse<SalaryRevisionDto>>;

/// <summary>The proposer withdraws a revision still waiting for a decision.</summary>
public sealed record CancelSalaryRevisionCommand(Guid Id) : IRequest<ApiResponse<SalaryRevisionDto>>;

/// <summary>The body of the forward and approve requests.</summary>
public sealed record SalaryRevisionNoteRequest(string? Note);

/// <summary>The body of the reject request.</summary>
public sealed record SalaryRevisionRejectRequest(string? Reason);
