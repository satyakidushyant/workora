namespace Workora.Application.Common.Interfaces;

/// <summary>Cached facts of one company inside a tenant.</summary>
public sealed record TenantCompanyInfo(int Id, Guid Uuid, string Code, string Name, bool IsActive);
