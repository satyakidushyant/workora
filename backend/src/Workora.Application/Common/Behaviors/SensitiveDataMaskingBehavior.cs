using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;

namespace Workora.Application.Common.Behaviors;

/// <summary>
/// Masks <see cref="SensitiveDataAttribute"/> properties of a response when the caller is a platform user in support
/// mode without <c>superadmin.tenant.sensitive</c> (MultiTenancy_Architecture.md §7, MT-P-03).
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
public sealed class SensitiveDataMaskingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ITenantContext _tenantContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="SensitiveDataMaskingBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="tenantContext">The tenant context.</param>
    public SensitiveDataMaskingBehavior(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();
        if (!_tenantContext.CanViewSensitiveData)
        {
            SensitiveDataMasker.Mask(response);
        }

        return response;
    }
}
