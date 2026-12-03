namespace Workora.Application.Features.Tenancy.DTOs;

/// <summary>
/// A per-tenant module add-on (enabled) or removal (disabled).
/// </summary>
/// <param name="ModuleCode">The module code.</param>
/// <param name="IsEnabled">True to add, false to remove.</param>
public sealed record ModuleOverrideDto(string ModuleCode, bool IsEnabled);
