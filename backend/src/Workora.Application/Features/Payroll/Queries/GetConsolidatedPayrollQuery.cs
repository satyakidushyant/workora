using MediatR;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Payroll.Queries;

/// <summary>
/// Gets the payroll of every company the caller may see from <c>From</c> to <c>To</c> (months as yyyy-MM, at most 24); by default from
/// the start of the current financial year (April) to the current month, India time.
/// </summary>
/// <param name="From">The first month.</param>
/// <param name="To">The last month.</param>
public sealed record GetConsolidatedPayrollQuery(string? From = null, string? To = null) : IRequest<ApiResponse<ConsolidatedPayrollDto>>;
