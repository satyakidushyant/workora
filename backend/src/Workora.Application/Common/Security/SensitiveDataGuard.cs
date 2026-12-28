using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Errors;

namespace Workora.Application.Common.Security;

/// <summary>Keeps files with pay and identity numbers out of support sessions (MT-P-03).</summary>
public static class SensitiveDataGuard
{
    /// <summary>Refuses with 403 in support mode without <c>superadmin.tenant.sensitive</c>.</summary>
    /// <param name="tenant">The caller's tenant context.</param>
    /// <param name="message">What is not available, in plain words.</param>
    public static void RequireSensitiveData(this ITenantContext tenant, string message)
    {
        if (!tenant.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted, message);
        }
    }
}
