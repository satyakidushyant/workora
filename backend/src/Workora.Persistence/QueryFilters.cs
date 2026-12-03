namespace Workora.Persistence;

/// <summary>
/// Names of the EF Core named query filters applied by convention in <see cref="AppDbContext"/>.
/// Use with <c>IgnoreQueryFilters([QueryFilters.Tenant])</c> — only in platform features, seeders and sign-in paths.
/// </summary>
public static class QueryFilters
{
    /// <summary>Hides soft-deleted rows.</summary>
    public const string SoftDelete = "SoftDelete";

    /// <summary>Restricts rows to the current tenant.</summary>
    public const string Tenant = "Tenant";

    /// <summary>Restricts company-scoped rows to the caller's allowed companies.</summary>
    public const string Company = "Company";
}
