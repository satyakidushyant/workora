using FluentValidation;
using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Commands;

/// <summary>Approves a pending loan; <c>DisbursementDate</c> is when the money is paid out.</summary>
public record ApproveLoanCommand(int Id, DateOnly DisbursementDate) : IRequest<ApiResponse<LoanDto>>;
