using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace Workora.API.Models;

/// <summary>
/// Optional body of an organization status change.
/// </summary>
/// <param name="Reason">The reason.</param>
public sealed record TenantStatusRequest(string? Reason);
