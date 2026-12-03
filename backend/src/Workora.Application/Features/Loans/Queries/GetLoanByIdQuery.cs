using FluentValidation;
using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Queries;

/// <summary>Gets one loan with its schedule.</summary>
public record GetLoanByIdQuery(int Id) : IRequest<ApiResponse<LoanDto>>;
