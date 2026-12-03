using FluentValidation;
using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Commands;

/// <summary>The signed-in employee asks for a loan or salary advance.</summary>
public record ApplyForLoanCommand(LoanType LoanType, decimal PrincipalAmount, int TenureMonths, string Reason) : IRequest<ApiResponse<LoanDto>>;
