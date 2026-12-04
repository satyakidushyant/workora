using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.Reports.Common;

/// <summary>Works out the signed-in <see cref="ReportActor"/>.</summary>
public sealed class ReportActorResolver : IReportActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Initializes a new instance of the <see cref="ReportActorResolver"/> class.</summary>
    public ReportActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser)
    {
        _self = self;
        _currentUser = currentUser;
    }

    /// <summary>The signed-in user.</summary>
    public async Task<ReportActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var payroll = _currentUser.HasPermission(PolicyNames.Payroll.View);
        return new ReportActor(employee?.Id,
            _currentUser.HasPermission(PolicyNames.Reports.View),
            _currentUser.HasPermission(PolicyNames.Reports.Export),
            CompanyWide: payroll || _currentUser.HasPermission(PolicyNames.Employees.Update),
            CanSeePayroll: payroll);
    }
}
