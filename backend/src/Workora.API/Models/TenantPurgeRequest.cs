using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace Workora.API.Models;

/// <summary>Body of the purge request.</summary>
/// <param name="ConfirmCode">The organization code, typed again to confirm.</param>
public sealed record TenantPurgeRequest(string ConfirmCode);
