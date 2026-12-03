using Workora.Domain.Exceptions;

namespace Workora.Domain.Common;

/// <summary>
/// Shared invariant: a row can never be moved from one tenant to another.
/// </summary>
internal static class TenantGuard
{
    public static void EnsureAssignable(int current, int requested)
    {
        if (requested <= 0)
        {
            throw new DomainException("Tenant identifier must be a positive value.");
        }

        if (current != 0 && current != requested)
        {
            throw new DomainException("An entity cannot be moved to another tenant.");
        }
    }

    public static void EnsureAssignable(int? current, int? requested)
    {
        if (requested is <= 0)
        {
            throw new DomainException("Tenant identifier must be a positive value.");
        }

        if (current.HasValue && current != requested)
        {
            throw new DomainException("An entity cannot be moved to another tenant.");
        }
    }
}
