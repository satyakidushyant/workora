namespace Workora.Domain.Interfaces;

/// <summary>Whose reviews or goals a user sees: everything in the company, or those of the people they manage.</summary>
public record PerformanceScope(int CompanyId, bool All, int? ManagerEmployeeId);
