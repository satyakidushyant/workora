using FluentValidation;
using MediatR;

namespace Workora.Application.Features.SuperAdmin.Common;

/// <summary>
/// Lifecycle actions a platform user can take on an organization.
/// </summary>
public enum TenantStatusAction
{
    /// <summary>Suspend: users other than its TenantAdmins cannot sign in.</summary>
    Suspend = 1,

    /// <summary>Reactivate a suspended, expired or past-due organization.</summary>
    Reactivate = 2,

    /// <summary>Cancel: nobody can sign in; every session ends.</summary>
    Cancel = 3
}
