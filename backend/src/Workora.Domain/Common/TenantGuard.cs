using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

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
            throw new DomainException(TenancyMessages.TenantIdentifierMustBePositiveValue);
        }

        if (current != 0 && current != requested)
        {
            throw new DomainException(TenancyMessages.EntityCannotBeMovedToAnother);
        }
    }

    public static void EnsureAssignable(int? current, int? requested)
    {
        if (requested is <= 0)
        {
            throw new DomainException(TenancyMessages.TenantIdentifierMustBePositiveValue);
        }

        if (current.HasValue && current != requested)
        {
            throw new DomainException(TenancyMessages.EntityCannotBeMovedToAnother);
        }
    }
}
