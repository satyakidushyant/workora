namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for application startup.</summary>
public static class StartupLogMessages
{
    public const string PrivateNumbersEncrypted = "Encrypted the bank and identity numbers of {Rows} records and masked them in {Entries} audit entries.";
    public const string ErrorOccurredDuringDatabaseMigrationOr = "An error occurred during database migration or seeding.";
}
