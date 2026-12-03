using FluentValidation;
using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Commands;

/// <summary>Rejects a pending loan.</summary>
public record RejectLoanCommand(int Id, string Reason) : IRequest<ApiResponse<LoanDto>>;
