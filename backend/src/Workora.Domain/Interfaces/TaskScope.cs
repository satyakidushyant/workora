namespace Workora.Domain.Interfaces;

/// <summary>Which tasks a list covers.</summary>
/// <param name="CompanyId">Company.</param>
/// <param name="All">Every task of the company (HR).</param>
/// <param name="ManagerEmployeeId">Tasks of this manager's direct reports.</param>
/// <param name="CreatorUserUuid">Tasks this user created.</param>
public record TaskScope(int CompanyId, bool All, int? ManagerEmployeeId, Guid? CreatorUserUuid);
