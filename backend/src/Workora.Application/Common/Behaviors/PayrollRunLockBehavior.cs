using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;

namespace Workora.Application.Common.Behaviors;

/// <summary>
/// Takes the payroll month lock before any command that creates or changes a payroll run (NFR-SEC.6, NFR-PERF.1), so two
/// people cannot calculate, approve, cancel or pay the same month at the same time.
/// </summary>
public class PayrollRunLockBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly IPayrollRunLock _lock;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the behavior.</summary>
    /// <param name="payrollLock">The payroll month lock.</param>
    /// <param name="tenant">The tenant context (the active company).</param>
    /// <param name="ids">Turns the run or company uuid of the command into its id.</param>
    public PayrollRunLockBehavior(IPayrollRunLock payrollLock, ITenantContext tenant, IEntityIdResolver ids)
    {
        _lock = payrollLock;
        _tenant = tenant;
        _ids = ids;
    }

    /// <inheritdoc />
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        switch (request)
        {
            case IPayrollRunCommand run:
                // An unknown run takes no lock: the handler refuses it anyway.
                if (await _ids.FindIdAsync<PayrollRun>(run.LockedRunId, cancellationToken) is int runId)
                {
                    await _lock.AcquireForRunAsync(runId, cancellationToken);
                }

                break;
            case IPayrollPeriodCommand period:
                // An unknown company takes no lock: the handler refuses it anyway.
                var companyId = period.LockedCompanyId is Guid uuid ? await _ids.FindIdAsync<Company>(uuid, cancellationToken) : _tenant.ResolveCompanyId();
                if (companyId is int id)
                {
                    await _lock.AcquireAsync(id, period.PeriodYear, period.PeriodMonth, cancellationToken);
                }

                break;
        }

        return await next();
    }
}
