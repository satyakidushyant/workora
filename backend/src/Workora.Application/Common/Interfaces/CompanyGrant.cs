namespace Workora.Application.Common.Interfaces;

/// <summary>
/// One company access row of a user.
/// </summary>
public sealed record CompanyGrant(int CompanyId, bool IsDefault);
