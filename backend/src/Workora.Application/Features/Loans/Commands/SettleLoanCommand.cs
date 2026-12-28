using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Commands;

/// <summary>Closes an active loan early, paid off or written off.</summary>
public record SettleLoanCommand(Guid Id, LoanClosureKind Kind, DateOnly SettledOn, string Note) : IRequest<ApiResponse<LoanDto>>;
