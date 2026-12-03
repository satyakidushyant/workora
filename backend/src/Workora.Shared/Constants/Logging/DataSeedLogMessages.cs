namespace Workora.Shared.Constants.Logging;

/// <summary>Structured log templates for database seeding.</summary>
public static class DataSeedLogMessages
{
    public const string StartingWorkoraDatabaseSeedingProcess = "Starting Workora database seeding process...";
    public const string DatabaseConnectionFailedSeedingSkipped = "Database connection failed. Seeding skipped.";
    public const string WorkoraDatabaseSeedingCompletedSuccessfully = "Workora database seeding completed successfully.";
    public const string DatabaseSeedingFailedTransactionRolledBack = "Database seeding failed. Transaction rolled back.";
    public const string CheckingSystemPermissions = "Checking system permissions...";
    public const string AllSystemPermissionsAlreadyExist = "All system permissions already exist.";
    public const string NewPermissionsAdded = "{Count} new permissions added.";
    public const string StartingSystemRoleSeeding = "Starting system role seeding...";
    public const string SystemRoleSeedingCompleted = "System role seeding completed.";
    public const string CreatingSystemRole = "Creating system role: {RoleName}";
    public const string RoleSynchronizedAddedRemoved = "Role {RoleName} synchronized. Added: {Added}, Removed: {Removed}";
    public const string CheckingSubscriptionPlans = "Checking subscription plans...";
    public const string AddedDefaultModulesToSubscriptionPlan = "Added default modules to subscription plan: {PlanName}";
    public const string CreatedSubscriptionPlan = "Created subscription plan: {PlanName}";
    public const string CheckingRootSuperAdminAccount = "Checking Root SuperAdmin account...";
    public const string RootSuperAdminCreatedSuccessfully = "Root SuperAdmin created successfully: {Email}";
    public const string RootSuperAdminAlreadyExists = "Root SuperAdmin already exists: {Email}";
    public const string SuperAdminRoleAssignedTo = "SuperAdmin role assigned to {Email}";
}
