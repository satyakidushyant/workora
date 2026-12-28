using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Commands;

/// <summary>
/// HR has checked a loan request and sends it to finance, with an optional note (FR-25.5).
/// </summary>
/// <param name="Id">The loan ID.</param>
/// <param name="Note">A note for finance.</param>
public record ForwardLoanCommand(Guid Id, string? Note) : IRequest<ApiResponse<LoanDto>>;
