namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>
/// One company's part of the field board: everyone in it (<paramref name="ManagerId"/> null) or one manager's direct reports.
/// </summary>
/// <param name="CompanyId">The company.</param>
/// <param name="ManagerId">The manager whose direct reports are shown, or null for everyone.</param>
public sealed record FieldBoardScope(int CompanyId, int? ManagerId)
{
    /// <summary>
    /// The companies the board covers and how (FR-27.4): the same rule as for the active company, applied in each company. Someone who
    /// manages field work sees everyone there; a field viewer sees their direct reports there; a company where neither holds is left out.
    /// </summary>
    /// <param name="actors">The caller as a field actor in each company they may use.</param>
    /// <returns>The scopes, by company id.</returns>
    public static IReadOnlyList<FieldBoardScope> For(IReadOnlyDictionary<int, FieldActor> actors) =>
        actors.Select(a => (CompanyId: a.Key, Scope: a.Value.ListScope()))
            .Where(x => x.Scope.Allowed)
            .OrderBy(x => x.CompanyId)
            .Select(x => new FieldBoardScope(x.CompanyId, x.Scope.ManagerId))
            .ToList();
}
