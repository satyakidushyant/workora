using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Expenses.Common;

/// <summary>
/// Works out the signed-in user as an expense reviewer.
/// </summary>
public sealed class ExpenseReviewerResolver : IExpenseReviewerResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="ExpenseReviewerResolver"/> class.</summary>
    public ExpenseReviewerResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser)
    {
        _self = self;
        _currentUser = currentUser;
    }

    /// <summary>The signed-in user as a reviewer.</summary>
    public async Task<ExpenseReviewer> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        return new ExpenseReviewer(
            employee?.Id,
            _currentUser.HasPermission(PolicyNames.Expenses.Finance),
            _currentUser.HasPermission(PolicyNames.Expenses.Approve));
    }
}
