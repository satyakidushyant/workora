using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses;

/// <summary>
/// Works out the signed-in user as an expense reviewer.
/// </summary>
public interface IExpenseReviewerResolver
{
    /// <summary>The signed-in user as a reviewer.</summary>
    Task<ExpenseReviewer> ResolveAsync(CancellationToken cancellationToken);
}
