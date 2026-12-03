using FluentValidation;
using MediatR;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses.Queries;

/// <summary>Reads a claim's receipt (the claimant or someone who can see the claim). Null data when not allowed or missing.</summary>
public record GetExpenseReceiptQuery(int Id) : IRequest<ApiResponse<ReceiptFile>>;
