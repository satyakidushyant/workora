using FluentValidation;
using MediatR;
using Workora.Application.Features.Loans.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Loans.Queries;

/// <summary>Gets the signed-in employee's loans with their schedules.</summary>
public record GetMyLoansQuery : IRequest<ApiResponse<IReadOnlyList<LoanDto>>>;
