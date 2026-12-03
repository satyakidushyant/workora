using MediatR;

namespace Workora.Application.Features.Expenses.Common;

/// <summary>
/// Works out the signed-in user as an expense reviewer.
/// </summary>
public interface IExpenseReviewerResolver
{
    /// <summary>The signed-in user as a reviewer.</summary>
    Task<ExpenseReviewer> ResolveAsync(CancellationToken cancellationToken);
}
